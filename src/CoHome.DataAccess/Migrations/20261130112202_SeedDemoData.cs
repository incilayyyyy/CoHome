using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CoHome.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class SeedDemoData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Houses",
                columns: new[] { "Id", "Address", "CreatedAt", "Currency", "InviteCode", "Name" },
                values: new object[] { 1, "Caferağa Mah. Moda Cad. No:12 Kadıköy/İstanbul", new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), "TRY", "MODA26", "Moda Öğrenci Evi" });

            migrationBuilder.InsertData(
                table: "ExpenseCategories",
                columns: new[] { "Id", "CreatedAt", "DefaultShared", "HouseId", "Name" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), true, 1, "Market" },
                    { 2, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), true, 1, "Faturalar" },
                    { 3, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), true, 1, "Kira" },
                    { 4, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), true, 1, "Temizlik" },
                    { 5, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), false, 1, "Kişisel" }
                });

            migrationBuilder.InsertData(
                table: "InventoryItems",
                columns: new[] { "Id", "CreatedAt", "HouseId", "MinQuantity", "Name", "Quantity", "Unit" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), 1, 8m, "Tuvalet kağıdı", 6m, "rulo" },
                    { 2, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), 1, 1m, "Bulaşık deterjanı", 2m, "şişe" },
                    { 3, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), 1, 1m, "Çöp poşeti", 1m, "paket" },
                    { 4, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), 1, 1m, "Çamaşır deterjanı", 3m, "kg" }
                });

            migrationBuilder.InsertData(
                table: "Rooms",
                columns: new[] { "Id", "Capacity", "CreatedAt", "HouseId", "Name" },
                values: new object[,]
                {
                    { 1, 2, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), 1, "Büyük oda" },
                    { 2, 1, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), 1, "Balkonlu oda" },
                    { 3, 1, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), 1, "Küçük oda" }
                });

            migrationBuilder.InsertData(
                table: "TaskTemplates",
                columns: new[] { "Id", "CreatedAt", "Description", "Difficulty", "EstimatedMinutes", "HouseId", "Name", "RecurrenceDays" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), null, 4, 45, 1, "Banyo temizliği", 7 },
                    { 2, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), null, 3, 30, 1, "Mutfak temizliği", 7 },
                    { 3, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), null, 1, 10, 1, "Çöpleri çıkarma", 2 },
                    { 4, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), null, 2, 20, 1, "Salonu süpürme", 7 }
                });

            migrationBuilder.InsertData(
                table: "Users",
                columns: new[] { "Id", "CreatedAt", "Email", "FullName", "HouseId", "IsActive", "JoinedAt", "PasswordHash", "Phone", "Role", "RoomId" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), "ayse@cohome.demo", "Ayşe Yılmaz", 1, true, new DateTime(2026, 9, 15, 0, 0, 0, 0, DateTimeKind.Unspecified), "$2a$11$FjYAtQsNcK4Wct9euus73.hmq3UVaO6vogXNg9WgHPSIfo0YVR1YK", null, "HouseAdmin", 1 },
                    { 2, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), "burak@cohome.demo", "Burak Demir", 1, true, new DateTime(2026, 9, 15, 0, 0, 0, 0, DateTimeKind.Unspecified), "$2a$11$FjYAtQsNcK4Wct9euus73.hmq3UVaO6vogXNg9WgHPSIfo0YVR1YK", null, "Resident", 1 },
                    { 3, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), "can@cohome.demo", "Can Kaya", 1, true, new DateTime(2026, 9, 15, 0, 0, 0, 0, DateTimeKind.Unspecified), "$2a$11$FjYAtQsNcK4Wct9euus73.hmq3UVaO6vogXNg9WgHPSIfo0YVR1YK", null, "Resident", 2 },
                    { 4, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), "deniz@cohome.demo", "Deniz Arslan", 1, true, new DateTime(2026, 9, 15, 0, 0, 0, 0, DateTimeKind.Unspecified), "$2a$11$FjYAtQsNcK4Wct9euus73.hmq3UVaO6vogXNg9WgHPSIfo0YVR1YK", null, "Resident", 3 }
                });

            migrationBuilder.InsertData(
                table: "Availabilities",
                columns: new[] { "Id", "CreatedAt", "EndDate", "Note", "StartDate", "Type", "UserId" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 12, 13, 0, 0, 0, 0, DateTimeKind.Unspecified), "Final haftası", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Unspecified), "ExamWeek", 3 },
                    { 2, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Unspecified), "Ailemin yanına gidiyorum", new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), "Away", 4 }
                });

            migrationBuilder.InsertData(
                table: "Expenses",
                columns: new[] { "Id", "CategoryId", "CreatedAt", "Date", "HouseId", "PaidByUserId", "ReceiptId", "SplitMethod", "Title", "TotalAmount" },
                values: new object[,]
                {
                    { 1, 2, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Unspecified), 1, 1, null, "Equal", "Elektrik faturası (Kasım)", 800m },
                    { 2, 1, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 11, 14, 0, 0, 0, 0, DateTimeKind.Unspecified), 1, 2, null, "Equal", "Haftalık market", 480m },
                    { 3, 2, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 11, 18, 0, 0, 0, 0, DateTimeKind.Unspecified), 1, 3, null, "Equal", "İnternet faturası (Kasım)", 400m },
                    { 4, 4, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), 1, 1, null, "Itemized", "Temizlik malzemeleri", 260m }
                });

            migrationBuilder.InsertData(
                table: "Payments",
                columns: new[] { "Id", "Amount", "CreatedAt", "Date", "FromUserId", "HouseId", "IsConfirmed", "Note", "ToUserId" },
                values: new object[] { 1, 200m, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 11, 20, 0, 0, 0, 0, DateTimeKind.Unspecified), 4, 1, true, "Elektrik payım", 1 });

            migrationBuilder.InsertData(
                table: "Posts",
                columns: new[] { "Id", "AuthorUserId", "Body", "CreatedAt", "HouseId", "PostType", "ResolvedAt", "Status", "Title" },
                values: new object[] { 1, 1, "Pazar 20:00'de salonda kısa bir toplantı yapalım: aralık görev planı ve fatura bölüşümü.", new DateTime(2026, 11, 25, 19, 0, 0, 0, DateTimeKind.Unspecified), 1, "Announcement", null, "Open", "Pazar ev toplantısı" });

            migrationBuilder.InsertData(
                table: "Posts",
                columns: new[] { "Id", "AuthorUserId", "Body", "CreatedAt", "HouseId", "PostType", "Priority", "ResolvedAt", "Status", "Title" },
                values: new object[] { 2, 3, "Lavabo musluğu gece boyunca damlatıyor, conta değişmesi gerekebilir.", new DateTime(2026, 11, 26, 8, 30, 0, 0, DateTimeKind.Unspecified), 1, "Maintenance", "High", null, "InProgress", "Banyo musluğu damlatıyor" });

            migrationBuilder.InsertData(
                table: "Posts",
                columns: new[] { "Id", "AuthorUserId", "Body", "CreatedAt", "HouseId", "PostType", "ResolvedAt", "Status", "TargetUserId", "Title" },
                values: new object[] { 3, 4, "Son iki haftadır mutfakta bulaşıklar birkaç gün bekliyor. Mutfak temizliğini hep aynı kişiler yapıyor gibi hissediyorum.", new DateTime(2026, 11, 27, 22, 15, 0, 0, DateTimeKind.Unspecified), 1, "Complaint", null, "Open", null, "Bulaşıklar birikiyor" });

            migrationBuilder.InsertData(
                table: "ShoppingItems",
                columns: new[] { "Id", "BoughtAt", "BoughtByUserId", "CreatedAt", "ExpenseId", "HouseId", "InventoryItemId", "Name", "Quantity", "RequestedByUserId", "Status" },
                values: new object[,]
                {
                    { 1, null, null, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), null, 1, 1, "Tuvalet kağıdı", 12m, 2, "Requested" },
                    { 2, null, null, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), null, 1, null, "Süt", 2m, 4, "Requested" }
                });

            migrationBuilder.InsertData(
                table: "TaskAssignments",
                columns: new[] { "Id", "AssignedUserId", "CompletedAt", "CreatedAt", "DueDate", "Source", "Status", "TaskTemplateId" },
                values: new object[,]
                {
                    { 1, 2, new DateTime(2026, 11, 22, 18, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), "Manual", "Done", 1 },
                    { 2, 3, new DateTime(2026, 11, 24, 21, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), "Manual", "Late", 2 },
                    { 3, 4, new DateTime(2026, 11, 23, 12, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 11, 23, 0, 0, 0, 0, DateTimeKind.Unspecified), "Manual", "Done", 4 },
                    { 4, 1, new DateTime(2026, 11, 24, 9, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 11, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), "Manual", "Done", 3 },
                    { 5, 3, null, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 12, 6, 0, 0, 0, 0, DateTimeKind.Unspecified), "Manual", "Planned", 1 },
                    { 6, 4, null, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 12, 6, 0, 0, 0, 0, DateTimeKind.Unspecified), "Manual", "Planned", 2 },
                    { 7, 1, null, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 12, 5, 0, 0, 0, 0, DateTimeKind.Unspecified), "Manual", "Planned", 4 },
                    { 8, 2, null, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Unspecified), "Manual", "Planned", 3 }
                });

            migrationBuilder.InsertData(
                table: "ExpenseItems",
                columns: new[] { "Id", "Amount", "CreatedAt", "ExpenseId", "IsShared", "Name", "OwnerUserId", "Quantity", "UnitPrice" },
                values: new object[,]
                {
                    { 1, 130m, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), 4, true, "Bulaşık deterjanı", null, 2m, 65m },
                    { 2, 70m, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), 4, true, "Çamaşır suyu", null, 2m, 35m },
                    { 3, 60m, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), 4, false, "Çikolata", 1, 3m, 20m }
                });

            migrationBuilder.InsertData(
                table: "ExpenseShares",
                columns: new[] { "Id", "CreatedAt", "ExpenseId", "ShareAmount", "UserId" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), 1, 200m, 1 },
                    { 2, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), 1, 200m, 2 },
                    { 3, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), 1, 200m, 3 },
                    { 4, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), 1, 200m, 4 },
                    { 5, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), 2, 120m, 1 },
                    { 6, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), 2, 120m, 2 },
                    { 7, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), 2, 120m, 3 },
                    { 8, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), 2, 120m, 4 },
                    { 9, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), 3, 100m, 1 },
                    { 10, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), 3, 100m, 2 },
                    { 11, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), 3, 100m, 3 },
                    { 12, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), 3, 100m, 4 },
                    { 13, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), 4, 110m, 1 },
                    { 14, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), 4, 50m, 2 },
                    { 15, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), 4, 50m, 3 },
                    { 16, new DateTime(2026, 11, 1, 10, 0, 0, 0, DateTimeKind.Unspecified), 4, 50m, 4 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Availabilities",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Availabilities",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "ExpenseCategories",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "ExpenseCategories",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "ExpenseItems",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "ExpenseItems",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "ExpenseItems",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "ExpenseShares",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "ExpenseShares",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "ExpenseShares",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "ExpenseShares",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "ExpenseShares",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "ExpenseShares",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "ExpenseShares",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "ExpenseShares",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "ExpenseShares",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "ExpenseShares",
                keyColumn: "Id",
                keyValue: 10);

            migrationBuilder.DeleteData(
                table: "ExpenseShares",
                keyColumn: "Id",
                keyValue: 11);

            migrationBuilder.DeleteData(
                table: "ExpenseShares",
                keyColumn: "Id",
                keyValue: 12);

            migrationBuilder.DeleteData(
                table: "ExpenseShares",
                keyColumn: "Id",
                keyValue: 13);

            migrationBuilder.DeleteData(
                table: "ExpenseShares",
                keyColumn: "Id",
                keyValue: 14);

            migrationBuilder.DeleteData(
                table: "ExpenseShares",
                keyColumn: "Id",
                keyValue: 15);

            migrationBuilder.DeleteData(
                table: "ExpenseShares",
                keyColumn: "Id",
                keyValue: 16);

            migrationBuilder.DeleteData(
                table: "InventoryItems",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "InventoryItems",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "InventoryItems",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Payments",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Posts",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Posts",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Posts",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "ShoppingItems",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "ShoppingItems",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "TaskAssignments",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "TaskAssignments",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "TaskAssignments",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "TaskAssignments",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "TaskAssignments",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "TaskAssignments",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "TaskAssignments",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "TaskAssignments",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "Expenses",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Expenses",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Expenses",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Expenses",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "InventoryItems",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "TaskTemplates",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "TaskTemplates",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "TaskTemplates",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "TaskTemplates",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "ExpenseCategories",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "ExpenseCategories",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "ExpenseCategories",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Rooms",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Rooms",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Rooms",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Houses",
                keyColumn: "Id",
                keyValue: 1);
        }
    }
}
