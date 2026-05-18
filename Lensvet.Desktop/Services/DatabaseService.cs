using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Lensvet.Desktop.Models;

namespace Lensvet.Desktop.Services
{
    public class DatabaseService
    {
        private readonly string _connectionString;

        public DatabaseService()
        {
            _connectionString = "Server=(localdb)\\MSSQLLocalDB;Database=LensvetDB;Trusted_Connection=True;";
        }

        // ==================== АВТОРИЗАЦИЯ ====================
        public async Task<User?> Login(string username, string password)
        {
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();

            var query = @"
                SELECT u.Id, u.Username, r.Name as Role, e.LastName, e.FirstName
                FROM Users u
                LEFT JOIN Roles r ON u.RoleId = r.Id
                LEFT JOIN Employees e ON u.EmployeeId = e.Id
                WHERE u.Username = @user AND u.PasswordHash = @pass AND u.IsActive = 1";

            using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@user", username);
            cmd.Parameters.AddWithValue("@pass", password);

            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new User
                {
                    Id = reader.GetInt32(0),
                    Username = reader.GetString(1),
                    Role = reader.GetString(2),
                    FullName = reader.IsDBNull(3) ? reader.GetString(1) : $"{reader.GetString(3)} {reader.GetString(4)}"
                };
            }
            return null;
        }

        // ==================== СТАТИСТИКА ====================
        public async Task<(int Total, int Active, int Completed, int Emergency, int Workers)> GetStats()
        {
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();

            var total = (int)await new SqlCommand("SELECT COUNT(*) FROM RepairRequests", conn).ExecuteScalarAsync();
            var active = (int)await new SqlCommand("SELECT COUNT(*) FROM RepairRequests WHERE StatusId != 4", conn).ExecuteScalarAsync();
            var completed = (int)await new SqlCommand("SELECT COUNT(*) FROM RepairRequests WHERE StatusId = 4", conn).ExecuteScalarAsync();
            var emergency = (int)await new SqlCommand("SELECT COUNT(*) FROM RepairRequests WHERE PriorityLevel = 1 AND StatusId != 4", conn).ExecuteScalarAsync();
            var workers = (int)await new SqlCommand("SELECT COUNT(*) FROM Employees WHERE IsAvailable = 1 AND IsActive = 1", conn).ExecuteScalarAsync();

            return (total, active, completed, emergency, workers);
        }

        // ==================== ЗАЯВКИ ====================
        public async Task<List<RepairRequest>> GetRequests()
        {
            var list = new List<RepairRequest>();
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();

            var query = @"
                SELECT r.Id, r.Address, r.Description, r.PriorityLevel, 
                       s.Name as StatusName, 
                       ISNULL(e.LastName + ' ' + e.FirstName, 'Не назначен') as WorkerName,
                       r.CreatedAt, r.StatusId, r.CompletionReport, r.CompletedAt, r.Rating
                FROM RepairRequests r
                LEFT JOIN RequestStatuses s ON r.StatusId = s.Id
                LEFT JOIN Employees e ON r.AssignedToEmployeeId = e.Id
                ORDER BY r.CreatedAt DESC";

            using var cmd = new SqlCommand(query, conn);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var item = new RepairRequest();
                item.Id = reader.GetInt32(0);
                item.Address = reader.GetString(1);
                item.Description = reader.GetString(2);
                item.PriorityLevel = reader.GetInt32(3);
                item.StatusName = reader.GetString(4);
                item.AssignedEmployeeName = reader.GetString(5);
                item.CreatedAt = reader.GetDateTime(6);
                item.StatusId = reader.GetInt32(7);
                item.WorkerReport = reader.IsDBNull(8) ? null : reader.GetString(8);
                item.CompletedAt = reader.IsDBNull(9) ? null : reader.GetDateTime(9);
                item.Rating = reader.IsDBNull(10) ? null : reader.GetInt32(10);
                list.Add(item);
            }
            return list;
        }

        public async Task<int> CreateRequest(string address, string description, int priority)
        {
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();

            var year = DateTime.Now.Year;
            var getMaxCmd = new SqlCommand(
                "SELECT ISNULL(MAX(CAST(SUBSTRING(RequestNumber, 8, 4) AS INT)), 0) FROM RepairRequests WHERE RequestNumber LIKE @pattern",
                conn);
            getMaxCmd.Parameters.AddWithValue("@pattern", $"З-{year}-%");

            var maxNum = await getMaxCmd.ExecuteScalarAsync();
            int next = Convert.ToInt32(maxNum) + 1;
            var number = $"З-{year}-{next:D4}";

            var query = @"
                INSERT INTO RepairRequests (RequestNumber, RequestTypeId, DistrictId, Address, Description, PriorityLevel, StatusId, CreatedByDispatcherId, CreatedAt)
                VALUES (@num, 1, 1, @addr, @desc, @priority, 1, 1, GETDATE());
                SELECT SCOPE_IDENTITY();";

            using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@num", number);
            cmd.Parameters.AddWithValue("@addr", address);
            cmd.Parameters.AddWithValue("@desc", description);
            cmd.Parameters.AddWithValue("@priority", priority);

            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }

        public async Task<bool> UpdateRequest(int id, string address, string description, int priority)
        {
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();

            var query = "UPDATE RepairRequests SET Address = @addr, Description = @desc, PriorityLevel = @priority WHERE Id = @id";
            using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@addr", address);
            cmd.Parameters.AddWithValue("@desc", description);
            cmd.Parameters.AddWithValue("@priority", priority);
            cmd.Parameters.AddWithValue("@id", id);

            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        public async Task<bool> DeleteRequest(int id)
        {
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();

            var query = "DELETE FROM RepairRequests WHERE Id = @id";
            using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@id", id);

            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        // ==================== НАЗНАЧЕНИЕ ====================
        public async Task<bool> AssignWorker(int requestId, int workerId)
        {
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();
            using var trans = conn.BeginTransaction();

            try
            {
                var cmd1 = new SqlCommand("UPDATE RepairRequests SET AssignedToEmployeeId = @wid, StatusId = 2 WHERE Id = @rid", conn, trans);
                cmd1.Parameters.AddWithValue("@wid", workerId);
                cmd1.Parameters.AddWithValue("@rid", requestId);
                await cmd1.ExecuteNonQueryAsync();

                var cmd2 = new SqlCommand("UPDATE Employees SET IsAvailable = 0 WHERE Id = @wid", conn, trans);
                cmd2.Parameters.AddWithValue("@wid", workerId);
                await cmd2.ExecuteNonQueryAsync();

                trans.Commit();
                return true;
            }
            catch { trans.Rollback(); return false; }
        }

        // ==================== ЗАВЕРШЕНИЕ ====================
        public async Task<bool> CompleteRequest(int requestId, int rating, string comment, int workerId)
        {
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();
            using var trans = conn.BeginTransaction();

            try
            {
                var cmd1 = new SqlCommand(@"
            UPDATE RepairRequests 
            SET StatusId = 4, CompletedAt = GETDATE(), Rating = @rating, CompletionReport = @comment 
            WHERE Id = @rid", conn, trans);
                cmd1.Parameters.AddWithValue("@rating", rating);
                cmd1.Parameters.AddWithValue("@comment", comment);
                cmd1.Parameters.AddWithValue("@rid", requestId);
                await cmd1.ExecuteNonQueryAsync();

                var cmd2 = new SqlCommand("UPDATE Employees SET IsAvailable = 1 WHERE Id = @wid", conn, trans);
                cmd2.Parameters.AddWithValue("@wid", workerId);
                await cmd2.ExecuteNonQueryAsync();

                var cmd3 = new SqlCommand(@"
            INSERT INTO RequestComments (RequestId, EmployeeId, Comment, IsInternal, CreatedAt)
            VALUES (@rid, @wid, @comment, 0, GETDATE())", conn, trans);
                cmd3.Parameters.AddWithValue("@rid", requestId);
                cmd3.Parameters.AddWithValue("@wid", workerId);
                cmd3.Parameters.AddWithValue("@comment", comment);
                await cmd3.ExecuteNonQueryAsync();

                trans.Commit();
                return true;
            }
            catch
            {
                trans.Rollback();
                return false;
            }
        }

        // ==================== СОТРУДНИКИ ====================
        public async Task<List<Employee>> GetEmployees()
        {
            var list = new List<Employee>();
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();

            var query = "SELECT Id, LastName, FirstName, Position, PhoneNumber, IsAvailable FROM Employees WHERE IsActive = 1";
            using var cmd = new SqlCommand(query, conn);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var item = new Employee();
                item.Id = reader.GetInt32(0);
                item.LastName = reader.GetString(1);
                item.FirstName = reader.GetString(2);
                item.Position = reader.GetString(3);
                item.PhoneNumber = reader.GetString(4);
                item.IsAvailable = reader.GetBoolean(5);
                list.Add(item);
            }
            return list;
        }

        public async Task<List<Employee>> GetAvailableWorkers()
        {
            var list = new List<Employee>();
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();

            var query = "SELECT Id, LastName, FirstName, Position FROM Employees WHERE IsAvailable = 1 AND IsActive = 1";
            using var cmd = new SqlCommand(query, conn);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var item = new Employee();
                item.Id = reader.GetInt32(0);
                item.LastName = reader.GetString(1);
                item.FirstName = reader.GetString(2);
                item.Position = reader.GetString(3);
                item.IsAvailable = true;
                list.Add(item);
            }
            return list;
        }

        public async Task<int> AddEmployee(string lastName, string firstName, string position, string phone)
        {
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();

            // Генерируем табельный номер
            var personnel = $"EMP{DateTime.Now:yyyyMMddHHmmss}";

            // RoleId = 3 для обычных сотрудников (Worker)
            // Если у тебя другие роли, проверь в таблице Roles
            int roleId = 3; // Worker

            var query = @"
        INSERT INTO Employees (PersonnelNumber, LastName, FirstName, Position, PhoneNumber, RoleId, HireDate, IsAvailable, IsActive)
        VALUES (@pn, @last, @first, @pos, @phone, @roleId, GETDATE(), 1, 1);
        SELECT SCOPE_IDENTITY();";

            using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@pn", personnel);
            cmd.Parameters.AddWithValue("@last", lastName);
            cmd.Parameters.AddWithValue("@first", firstName);
            cmd.Parameters.AddWithValue("@pos", position);
            cmd.Parameters.AddWithValue("@phone", phone);
            cmd.Parameters.AddWithValue("@roleId", roleId);

            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }

        public async Task<bool> UpdateEmployee(int id, string lastName, string firstName, string position, string phone)
        {
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();

            var query = "UPDATE Employees SET LastName = @last, FirstName = @first, Position = @pos, PhoneNumber = @phone WHERE Id = @id";
            using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@last", lastName);
            cmd.Parameters.AddWithValue("@first", firstName);
            cmd.Parameters.AddWithValue("@pos", position);
            cmd.Parameters.AddWithValue("@phone", phone);
            cmd.Parameters.AddWithValue("@id", id);

            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        public async Task<bool> DeleteEmployee(int id)
        {
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();

            var query = "UPDATE Employees SET IsActive = 0 WHERE Id = @id";
            using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@id", id);

            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        // ==================== ТИПЫ И РАЙОНЫ ====================
        public async Task<List<RequestType>> GetRequestTypes()
        {
            var list = new List<RequestType>();
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();

            using var cmd = new SqlCommand("SELECT Id, Name FROM RequestTypes", conn);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var item = new RequestType();
                item.Id = reader.GetInt32(0);
                item.Name = reader.GetString(1);
                list.Add(item);
            }
            return list;
        }

        public async Task<List<District>> GetDistricts()
        {
            var list = new List<District>();
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();

            using var cmd = new SqlCommand("SELECT Id, Name FROM Districts WHERE IsActive = 1", conn);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var item = new District();
                item.Id = reader.GetInt32(0);
                item.Name = reader.GetString(1);
                list.Add(item);
            }
            return list;
        }

       

        public async Task<int> CreateRequestWithParams(string address, string description, int priority, int requestTypeId, int districtId)
        {
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();

            var year = DateTime.Now.Year;
            var getMaxCmd = new SqlCommand("SELECT ISNULL(MAX(CAST(SUBSTRING(RequestNumber, 8, 4) AS INT)), 0) FROM RepairRequests WHERE RequestNumber LIKE @pattern", conn);
            getMaxCmd.Parameters.AddWithValue("@pattern", $"З-{year}-%");
            var maxNum = await getMaxCmd.ExecuteScalarAsync();
            int next = Convert.ToInt32(maxNum) + 1;
            var number = $"З-{year}-{next:D4}";

            var query = @"
        INSERT INTO RepairRequests (RequestNumber, RequestTypeId, DistrictId, Address, Description, PriorityLevel, StatusId, CreatedByDispatcherId, CreatedAt)
        VALUES (@num, @typeId, @districtId, @addr, @desc, @priority, 1, 1, GETDATE());
        SELECT SCOPE_IDENTITY();";

            using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@num", number);
            cmd.Parameters.AddWithValue("@typeId", requestTypeId);
            cmd.Parameters.AddWithValue("@districtId", districtId);
            cmd.Parameters.AddWithValue("@addr", address);
            cmd.Parameters.AddWithValue("@desc", description);
            cmd.Parameters.AddWithValue("@priority", priority);

            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }

        // ==================== СМЕНА ПАРОЛЯ ====================
        public async Task<bool> ChangePassword(int userId, string oldPassword, string newPassword)
        {
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();

            var checkCmd = new SqlCommand("SELECT COUNT(*) FROM Users WHERE Id = @id AND PasswordHash = @old", conn);
            checkCmd.Parameters.AddWithValue("@id", userId);
            checkCmd.Parameters.AddWithValue("@old", oldPassword);
            var exists = (int)await checkCmd.ExecuteScalarAsync();

            if (exists == 0) return false;

            var updateCmd = new SqlCommand("UPDATE Users SET PasswordHash = @new WHERE Id = @id", conn);
            updateCmd.Parameters.AddWithValue("@new", newPassword);
            updateCmd.Parameters.AddWithValue("@id", userId);
            await updateCmd.ExecuteNonQueryAsync();

            return true;
        }
    }
}