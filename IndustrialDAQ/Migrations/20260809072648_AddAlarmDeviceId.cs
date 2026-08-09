using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndustrialDAQ.Migrations
{
    /// <inheritdoc />
    public partial class AddAlarmDeviceId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "DeviceId",
                table: "AlarmRecords",
                type: "bigint",
                nullable: true);

            // 老报警回填：按设备名对上 Devices 表的 Id（新报警从此直接带 DeviceId）
            migrationBuilder.Sql(
                "UPDATE AlarmRecords SET DeviceId = " +
                "(SELECT TOP 1 Id FROM Devices WHERE Devices.DeviceName = AlarmRecords.DeviceName)");

            migrationBuilder.CreateIndex(
                name: "IX_AlarmRecords_DeviceId",
                table: "AlarmRecords",
                column: "DeviceId");

            migrationBuilder.AddForeignKey(
                name: "FK_AlarmRecords_Devices_DeviceId",
                table: "AlarmRecords",
                column: "DeviceId",
                principalTable: "Devices",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AlarmRecords_Devices_DeviceId",
                table: "AlarmRecords");

            migrationBuilder.DropIndex(
                name: "IX_AlarmRecords_DeviceId",
                table: "AlarmRecords");

            migrationBuilder.DropColumn(
                name: "DeviceId",
                table: "AlarmRecords");
        }
    }
}
