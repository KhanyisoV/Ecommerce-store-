using Microsoft.EntityFrameworkCore.Migrations;

public partial class MigratePasswordToHash : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Step 1: Add new columns (nullable first)
        migrationBuilder.AddColumn<byte[]>(
            name: "PasswordHash_New",
            table: "Users",
            type: "varbinary(max)",
            nullable: true);

        migrationBuilder.AddColumn<byte[]>(
            name: "PasswordSalt",
            table: "Users",
            type: "varbinary(max)",
            nullable: true);

        // Step 2: Drop old PasswordHash column
        migrationBuilder.DropColumn(
            name: "PasswordHash",
            table: "Users");

        // Step 3: Rename new column
        migrationBuilder.RenameColumn(
            name: "PasswordHash_New",
            table: "Users",
            newName: "PasswordHash");

        // Step 4: Make columns required
        migrationBuilder.AlterColumn<byte[]>(
            name: "PasswordHash",
            table: "Users",
            type: "varbinary(max)",
            nullable: false);

        migrationBuilder.AlterColumn<byte[]>(
            name: "PasswordSalt",
            table: "Users",
            type: "varbinary(max)",
            nullable: false);

        // Update other columns
        migrationBuilder.AlterColumn<string>(
            name: "Role",
            table: "Users",
            type: "nvarchar(20)",
            maxLength: 20,
            nullable: false,
            defaultValue: "user");

        migrationBuilder.AlterColumn<string>(
            name: "Phone",
            table: "Users",
            type: "nvarchar(20)",
            maxLength: 20,
            nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "PasswordSalt", table: "Users");
        
        migrationBuilder.AlterColumn<string>(
            name: "PasswordHash",
            table: "Users",
            type: "nvarchar(max)",
            nullable: false);
    }
}