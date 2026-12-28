using FluentMigrator;

namespace Order.Infrastructure.Migrations;

[Migration(202612280001)]
public sealed class CreateOrderTables : Migration
{
    public override void Up()
    {
        Create.Table("orders")
            .WithColumn("id").AsGuid().PrimaryKey()
            .WithColumn("status").AsString(20).NotNullable();

        Create.Table("order_items")
            .WithColumn("order_id").AsGuid().NotNullable()
            .WithColumn("line_number").AsInt32().NotNullable()
            .WithColumn("product_id").AsGuid().NotNullable()
            .WithColumn("quantity").AsInt32().NotNullable()
            .WithColumn("unit_price").AsCustom("numeric").NotNullable();

        Create.PrimaryKey("pk_order_items")
            .OnTable("order_items")
            .Columns("order_id", "line_number");

        Create.ForeignKey("fk_order_items_orders")
            .FromTable("order_items").ForeignColumn("order_id")
            .ToTable("orders").PrimaryColumn("id")
            .OnDelete(System.Data.Rule.Cascade);
    }

    public override void Down()
    {
        Delete.Table("order_items");
        Delete.Table("orders");
    }
}
