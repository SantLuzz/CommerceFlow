using FluentMigrator;

namespace Inventory.Infrastructure.Migrations;

[Migration(202612290003)]
public sealed class CreateStockReservations : Migration
{
    public override void Up()
    {
        Create.Table("stock_reservations").InSchema("public")
            .WithColumn("order_id").AsGuid().PrimaryKey()
            .WithColumn("status").AsCustom("text").NotNullable()
            .WithColumn("reason").AsCustom("text").Nullable()
            .WithColumn("created_at").AsCustom("timestamp with time zone").NotNullable();

        Execute.Sql("""
            ALTER TABLE public.stock_reservations
            ADD CONSTRAINT ck_stock_reservations_status CHECK (status IN ('Reserved', 'Rejected'))
            """);
    }

    public override void Down() => Delete.Table("stock_reservations").InSchema("public");
}
