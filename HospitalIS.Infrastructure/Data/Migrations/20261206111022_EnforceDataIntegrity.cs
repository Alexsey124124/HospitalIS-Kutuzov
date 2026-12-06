using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HospitalIS.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class EnforceDataIntegrity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP INDEX IF EXISTS IX_Consultations_AppointmentRequestId;
                DROP INDEX IF EXISTS IX_AppointmentRequests_DoctorId;
                DROP INDEX IF EXISTS IX_AppointmentRequests_PatientId;
                DROP INDEX IF EXISTS IX_AppointmentRequests_DoctorId_AppointmentDateTime;
                DROP INDEX IF EXISTS IX_AppointmentRequests_PatientId_AppointmentDateTime;
                DROP INDEX IF EXISTS IX_Users_Login;
                DROP INDEX IF EXISTS IX_Diagnoses_MKBCode;
                DROP INDEX IF EXISTS UX_Hospital_Users_Login;
                DROP INDEX IF EXISTS UX_Hospital_Diagnoses_MKBCode;
                DROP INDEX IF EXISTS UX_Hospital_Consultations_Appointment;
                DROP INDEX IF EXISTS UX_Hospital_Appointments_DoctorTime;
                DROP INDEX IF EXISTS UX_Hospital_Appointments_PatientTime;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Users_Login",
                table: "Users",
                column: "Login",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Diagnoses_MKBCode",
                table: "Diagnoses",
                column: "MKBCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Consultations_AppointmentRequestId",
                table: "Consultations",
                column: "AppointmentRequestId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AppointmentRequests_DoctorId_AppointmentDateTime",
                table: "AppointmentRequests",
                columns: new[] { "DoctorId", "AppointmentDateTime" },
                unique: true,
                filter: "Status <> 3");

            migrationBuilder.CreateIndex(
                name: "IX_AppointmentRequests_PatientId_AppointmentDateTime",
                table: "AppointmentRequests",
                columns: new[] { "PatientId", "AppointmentDateTime" },
                unique: true,
                filter: "Status <> 3");

            migrationBuilder.DropForeignKey(
                name: "FK_Doctors_Specializations_SpecializationId",
                table: "Doctors");

            migrationBuilder.AddForeignKey(
                name: "FK_Doctors_Specializations_SpecializationId",
                table: "Doctors",
                column: "SpecializationId",
                principalTable: "Specializations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Users_Login",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Diagnoses_MKBCode",
                table: "Diagnoses");

            migrationBuilder.DropIndex(
                name: "IX_Consultations_AppointmentRequestId",
                table: "Consultations");

            migrationBuilder.DropIndex(
                name: "IX_AppointmentRequests_DoctorId_AppointmentDateTime",
                table: "AppointmentRequests");

            migrationBuilder.DropIndex(
                name: "IX_AppointmentRequests_PatientId_AppointmentDateTime",
                table: "AppointmentRequests");

            migrationBuilder.CreateIndex(
                name: "IX_Consultations_AppointmentRequestId",
                table: "Consultations",
                column: "AppointmentRequestId");

            migrationBuilder.CreateIndex(
                name: "IX_AppointmentRequests_DoctorId",
                table: "AppointmentRequests",
                column: "DoctorId");

            migrationBuilder.CreateIndex(
                name: "IX_AppointmentRequests_PatientId",
                table: "AppointmentRequests",
                column: "PatientId");

            migrationBuilder.DropForeignKey(
                name: "FK_Doctors_Specializations_SpecializationId",
                table: "Doctors");

            migrationBuilder.AddForeignKey(
                name: "FK_Doctors_Specializations_SpecializationId",
                table: "Doctors",
                column: "SpecializationId",
                principalTable: "Specializations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
