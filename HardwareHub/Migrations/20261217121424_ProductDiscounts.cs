using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HardwareHub.Migrations
{
    /// <inheritdoc />
    public partial class ProductDiscounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "OldPrice",
                table: "Products",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            // Opening offers on databases that were seeded before this column existed
            migrationBuilder.Sql("UPDATE Products SET OldPrice = 1750 WHERE Slug = 'arduino-starter-kit-uno-200-parts' AND Price < 1750");
            migrationBuilder.Sql("UPDATE Products SET OldPrice = 780 WHERE Slug = 'arduino-uno-r3' AND Price < 780");
            migrationBuilder.Sql("UPDATE Products SET OldPrice = 420 WHERE Slug = 'esp32-devkit-v1' AND Price < 420");
            migrationBuilder.Sql("UPDATE Products SET OldPrice = 330 WHERE Slug = 'raspberry-pi-pico' AND Price < 330");
            migrationBuilder.Sql("UPDATE Products SET OldPrice = 850 WHERE Slug = '4wd-smart-robot-car-chassis-kit' AND Price < 850");
            migrationBuilder.Sql("UPDATE Products SET OldPrice = 70 WHERE Slug = 'sg90-micro-servo-9g' AND Price < 70");
            migrationBuilder.Sql("UPDATE Products SET OldPrice = 75 WHERE Slug = 'hc-sr04-ultrasonic-sensor' AND Price < 75");
            migrationBuilder.Sql("UPDATE Products SET OldPrice = 190 WHERE Slug = 'oled-0-96in-128x64-i2c-white' AND Price < 190");
            migrationBuilder.Sql("UPDATE Products SET OldPrice = 890 WHERE Slug = 'uni-t-ut33d-multimeter' AND Price < 890");
            migrationBuilder.Sql("UPDATE Products SET OldPrice = 1750 WHERE Slug = 'pinecil-v2-smart-soldering-iron' AND Price < 1750");
            migrationBuilder.Sql("UPDATE Products SET OldPrice = 95 WHERE Slug = 'breadboard-830-points' AND Price < 95");
            migrationBuilder.Sql("UPDATE Products SET OldPrice = 230 WHERE Slug = 'dht22-temperature-humidity' AND Price < 230");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OldPrice",
                table: "Products");
        }
    }
}
