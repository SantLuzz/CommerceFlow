using FluentMigrator;

namespace Inventory.Infrastructure.Migrations;

[Migration(202612290001)]
public sealed class CreateInventoryProducts : Migration
{
    public override void Up()
    {
        Create.Table("products")
            .WithColumn("id").AsGuid().PrimaryKey()
            .WithColumn("sku").AsString(64).NotNullable().Unique("uq_products_sku")
            .WithColumn("name").AsString(200).NotNullable()
            .WithColumn("available_quantity").AsInt32().NotNullable()
            .WithColumn("reserved_quantity").AsInt32().NotNullable()
            .WithColumn("version").AsInt64().NotNullable().WithDefaultValue(0);

        Execute.Sql("ALTER TABLE products ADD CONSTRAINT ck_products_available_nonnegative CHECK (available_quantity >= 0)");
        Execute.Sql("ALTER TABLE products ADD CONSTRAINT ck_products_reserved_nonnegative CHECK (reserved_quantity >= 0)");

        Insert.IntoTable("products").Row(new
        {
            id = Guid.Parse("11111111-1111-4111-8111-111111111111"),
            sku = "DEMO-IN-STOCK",
            name = "Demo product in stock",
            available_quantity = 10,
            reserved_quantity = 0,
            version = 0
        });

        Insert.IntoTable("products").Row(new
        {
            id = Guid.Parse("22222222-2222-4222-8222-222222222222"),
            sku = "DEMO-OUT-OF-STOCK",
            name = "Demo product out of stock",
            available_quantity = 0,
            reserved_quantity = 0,
            version = 0
        });
    }

    public override void Down() => Delete.Table("products");
}
