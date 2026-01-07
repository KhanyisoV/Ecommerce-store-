using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Ecom.Data;
using Ecom.Models;

namespace Ecom.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public ProductsController(ApplicationDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment; // Correct - matches the field name
        }

       // DTOs
        public class ProductDto
        {
            public int ProductId { get; set; }
            public string Name { get; set; } = string.Empty;
            public string Description { get; set; } = string.Empty;
            public decimal Price { get; set; }
            public int StockQuantity { get; set; }
            public string? ImageUrl { get; set; }  // Keep for backward compatibility (first image)
            public List<ProductImageDto> Images { get; set; } = new List<ProductImageDto>();  // ← NEW
            public int? CategoryId { get; set; }
            public bool IsActive { get; set; }
        }

        public class ProductImageDto  // ← NEW DTO
        {
            public int ProductImageId { get; set; }
            public string ImageUrl { get; set; } = string.Empty;
            public int DisplayOrder { get; set; }
            public bool IsPrimary { get; set; }
        }

        public class CreateProductDto
        {
            public string Name { get; set; } = string.Empty;
            public string? Description { get; set; }
            public decimal Price { get; set; }
            public int StockQuantity { get; set; }
            public int? CategoryId { get; set; }
        }

        public class UpdateProductDto
        {
            public string? Name { get; set; }
            public string? Description { get; set; }
            public decimal? Price { get; set; }
            public int? StockQuantity { get; set; }
            public int? CategoryId { get; set; }
            public bool? IsActive { get; set; }
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<ProductDto>>> GetProducts()
        {
            try
            {
                var products = await _context.Products
                    .Include(p => p.ProductImages)  // ← Include images
                    .Where(p => p.IsActive)
                    .Select(p => new ProductDto
                    {
                        ProductId = p.ProductId,
                        Name = p.Name ?? string.Empty,
                        Description = p.Description ?? string.Empty,
                        Price = p.Price,
                        StockQuantity = p.StockQuantity,
                        ImageUrl = p.ProductImages.OrderBy(i => i.DisplayOrder).FirstOrDefault().ImageUrl,  // ← First image for backward compatibility
                        Images = p.ProductImages
                            .OrderBy(i => i.DisplayOrder)
                            .Select(i => new ProductImageDto
                            {
                                ProductImageId = i.ProductImageId,
                                ImageUrl = i.ImageUrl,
                                DisplayOrder = i.DisplayOrder,
                                IsPrimary = i.IsPrimary
                            }).ToList(),  // ← NEW: All images
                        CategoryId = p.CategoryId,
                        IsActive = p.IsActive
                    })
                    .ToListAsync();

                return Ok(products);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error fetching products", error = ex.Message });
            }
        }

       

       [HttpPost]
        public async Task<ActionResult> CreateProduct([FromForm] CreateProductDto createDto, List<IFormFile>? images)  // ← Changed to List<IFormFile>
        {
            try
            {
                Console.WriteLine($"=== CREATE PRODUCT DEBUG ===");
                Console.WriteLine($"Name: {createDto.Name}");
                Console.WriteLine($"Price: {createDto.Price}");
                Console.WriteLine($"Images received: {images?.Count ?? 0}");

                var product = new Product
                {
                    Name = createDto.Name,
                    Description = createDto.Description,
                    Price = createDto.Price,
                    StockQuantity = createDto.StockQuantity,
                    CategoryId = createDto.CategoryId,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                _context.Products.Add(product);
                await _context.SaveChangesAsync();  // ← Save product first to get ProductId

                // Handle multiple images
                if (images != null && images.Count > 0)
                {
                    for (int i = 0; i < images.Count; i++)
                    {
                        var imageUrl = await SaveImage(images[i]);
                        var productImage = new ProductImage
                        {
                            ProductId = product.ProductId,
                            ImageUrl = imageUrl,
                            DisplayOrder = i,
                            IsPrimary = i == 0,  // First image is primary
                            CreatedAt = DateTime.UtcNow
                        };
                        _context.ProductImages.Add(productImage);
                    }
                    await _context.SaveChangesAsync();
                }

                // Fetch product with images for response
                var createdProduct = await _context.Products
                    .Include(p => p.ProductImages)
                    .FirstOrDefaultAsync(p => p.ProductId == product.ProductId);

                return Ok(new { 
                    success = true,
                    message = "Product created successfully",
                    product = new ProductDto
                    {
                        ProductId = createdProduct.ProductId,
                        Name = createdProduct.Name,
                        Description = createdProduct.Description,
                        Price = createdProduct.Price,
                        StockQuantity = createdProduct.StockQuantity,
                        CategoryId = createdProduct.CategoryId,
                        ImageUrl = createdProduct.ProductImages.FirstOrDefault()?.ImageUrl,
                        Images = createdProduct.ProductImages
                            .OrderBy(i => i.DisplayOrder)
                            .Select(i => new ProductImageDto
                            {
                                ProductImageId = i.ProductImageId,
                                ImageUrl = i.ImageUrl,
                                DisplayOrder = i.DisplayOrder,
                                IsPrimary = i.IsPrimary
                            }).ToList(),
                        IsActive = createdProduct.IsActive
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { 
                    success = false,
                    message = "Error creating product", 
                    error = ex.Message 
                });
            }
        }

        
        [HttpPut("{id}")]
        public async Task<ActionResult> UpdateProduct(int id, [FromForm] UpdateProductDto updateDto, List<IFormFile>? images)  // ← Changed to List
        {
            try
            {
                var product = await _context.Products
                    .Include(p => p.ProductImages)  // ← Include existing images
                    .FirstOrDefaultAsync(p => p.ProductId == id);
                    
                if (product == null)
                {
                    return NotFound(new { message = "Product not found" });
                }

                // Update product fields
                if (updateDto.Name != null) product.Name = updateDto.Name;
                if (updateDto.Description != null) product.Description = updateDto.Description;
                if (updateDto.Price.HasValue) product.Price = updateDto.Price.Value;
                if (updateDto.StockQuantity.HasValue) product.StockQuantity = updateDto.StockQuantity.Value;
                if (updateDto.CategoryId.HasValue) product.CategoryId = updateDto.CategoryId.Value;
                if (updateDto.IsActive.HasValue) product.IsActive = updateDto.IsActive.Value;
                
                product.UpdatedAt = DateTime.UtcNow;

                // Handle new images if provided
                if (images != null && images.Count > 0)
                {
                    // Delete old images from filesystem
                    foreach (var oldImage in product.ProductImages)
                    {
                        DeleteImage(oldImage.ImageUrl);
                    }
                    
                    // Remove old image records
                    _context.ProductImages.RemoveRange(product.ProductImages);
                    
                    // Add new images
                    for (int i = 0; i < images.Count; i++)
                    {
                        var imageUrl = await SaveImage(images[i]);
                        var productImage = new ProductImage
                        {
                            ProductId = product.ProductId,
                            ImageUrl = imageUrl,
                            DisplayOrder = i,
                            IsPrimary = i == 0,
                            CreatedAt = DateTime.UtcNow
                        };
                        _context.ProductImages.Add(productImage);
                    }
                }

                await _context.SaveChangesAsync();

                return Ok(new { 
                    success = true,
                    message = "Product updated successfully" 
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { 
                    success = false,
                    message = "Error updating product", 
                    error = ex.Message 
                });
            }
        }

        private async Task<string> SaveImage(IFormFile image)
{
    var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads");
    
    if (!Directory.Exists(uploadsFolder))
    {
        Directory.CreateDirectory(uploadsFolder);
    }

    var uniqueFileName = $"{Guid.NewGuid()}{Path.GetExtension(image.FileName)}";
    var filePath = Path.Combine(uploadsFolder, uniqueFileName);

    using (var fileStream = new FileStream(filePath, FileMode.Create))
    {
        await image.CopyToAsync(fileStream);
    }

    // Return absolute URL
    return $"http://localhost:5027/uploads/{uniqueFileName}";
}

        private void DeleteImage(string imageUrl)
        {
            if (string.IsNullOrEmpty(imageUrl)) return;
            
            try
            {
                var fileName = Path.GetFileName(imageUrl);
                var filePath = Path.Combine(_environment.WebRootPath, "uploads", fileName);
                
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error deleting image: {ex.Message}");
            }
        }
    


        [HttpDelete("{id}")]
        public async Task<ActionResult> DeleteProduct(int id)
        {
            try
            {
                var product = await _context.Products
                    .Include(p => p.ProductImages)  // ← Include images
                    .FirstOrDefaultAsync(p => p.ProductId == id);
                    
                if (product == null)
                {
                    return NotFound(new { message = "Product not found" });
                }

                // Delete all image files
                foreach (var image in product.ProductImages)
                {
                    DeleteImage(image.ImageUrl);
                }

                _context.Products.Remove(product);  // Cascade will delete ProductImages records
                await _context.SaveChangesAsync();

                return Ok(new { 
                    success = true,
                    message = "Product deleted successfully" 
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { 
                    success = false,
                    message = "Error deleting product", 
                    error = ex.Message 
                });
            }
        }

        [HttpGet("test")]
        public IActionResult Test()
        {
            var count = _context.Products.Count();
            return Ok(new { 
                message = "Products controller is working!", 
                timestamp = DateTime.UtcNow,
                productsCount = count
            });
        }
    }
}