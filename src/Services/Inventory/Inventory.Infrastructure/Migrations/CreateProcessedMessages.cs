using FluentMigrator;

namespace Inventory.Infrastructure.Migrations;

[Migration(202612290002)]
public sealed class CreateProcessedMessages : Migration
{
    public override void Up()
    {
        Create.Table("processed_messages").InSchema("public")
            .WithColumn("event_id").AsGuid().PrimaryKey()
            .WithColumn("order_id").AsGuid().NotNullable()
            .WithColumn("event_type").AsCustom("text").NotNullable()
            .WithColumn("processed_at").AsCustom("timestamp with time zone").NotNullable();

        Create.Index("ix_processed_messages_order_id")
            .OnTable("processed_messages").InSchema("public")
            .OnColumn("order_id").Ascending();
    }

    public override void Down() => Delete.Table("processed_messages").InSchema("public");
}
