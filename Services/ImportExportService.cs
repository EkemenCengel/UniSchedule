using System.Globalization;
using ClosedXML.Excel;
using CsvHelper;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Repositories.Data;
using Services.Models;

namespace Services
{
    public class ImportExportService : IImportExportService
    {
        private static readonly Dictionary<string, string[]> TemplateColumns = new(StringComparer.OrdinalIgnoreCase)
        {
            ["departments"] = new[] { "code", "name", "faculty" },
            ["courses"] = new[] { "code", "name", "hoursTheory", "hoursLab", "requiresLab", "departmentCode" },
            ["rooms"] = new[] { "code", "name", "capacity", "roomType", "building" },
            ["student-groups"] = new[] { "code", "name", "year", "studentCount", "departmentCode" },
            ["time-slots"] = new[] { "dayOfWeek", "startTime", "endTime", "slotOrder" },
            ["instructors"] = new[] { "title", "firstName", "lastName", "email", "departmentCode" },
            ["offerings"] = new[] { "courseCode", "instructorEmail", "studentGroupCode", "semesterName", "weeklySessionCount", "sessionDurationSlots", "requiredRoomType", "mustBeConsecutive" }
        };

        private readonly AppDbContext _context;

        public ImportExportService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<ImportValidationResultModel> ValidateAsync(string entity, IFormFile file, CancellationToken cancellationToken = default)
        {
            var rows = await ReadRowsAsync(file, cancellationToken);
            return await ValidateRowsAsync(entity, rows, cancellationToken);
        }

        public async Task<ImportValidationResultModel> ImportAsync(string entity, IFormFile file, CancellationToken cancellationToken = default)
        {
            var rows = await ReadRowsAsync(file, cancellationToken);
            var validation = await ValidateRowsAsync(entity, rows, cancellationToken);
            if (validation.ErrorCount > 0)
            {
                return validation;
            }

            await ApplyRowsAsync(entity, rows, cancellationToken);
            return validation;
        }

        public async Task<(byte[] Content, string ContentType, string FileName)> ExportAsync(string entity, string format, CancellationToken cancellationToken = default)
        {
            var rows = await BuildExportRowsAsync(entity, cancellationToken);
            return CreateFile(rows, entity, format);
        }

        public Task<(byte[] Content, string ContentType, string FileName)> GetTemplateAsync(string entity, string format, CancellationToken cancellationToken = default)
        {
            if (!TemplateColumns.TryGetValue(entity, out var columns))
            {
                throw new InvalidOperationException("Bu varlık türü için şablon dışa aktarımı desteklenmiyor.");
            }

            var rows = new List<Dictionary<string, string>>
            {
                columns.ToDictionary(x => x, _ => string.Empty, StringComparer.OrdinalIgnoreCase)
            };
            return Task.FromResult(CreateFile(rows, $"{entity}-template", format));
        }

        private async Task<List<Dictionary<string, string>>> ReadRowsAsync(IFormFile file, CancellationToken cancellationToken)
        {
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            return extension switch
            {
                ".xlsx" => await ReadExcelAsync(file, cancellationToken),
                _ => await ReadCsvAsync(file, cancellationToken)
            };
        }

        private async Task<List<Dictionary<string, string>>> ReadCsvAsync(IFormFile file, CancellationToken cancellationToken)
        {
            using var stream = file.OpenReadStream();
            using var reader = new StreamReader(stream);
            using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);
            await csv.ReadAsync();
            csv.ReadHeader();
            var headers = csv.HeaderRecord ?? Array.Empty<string>();
            var rows = new List<Dictionary<string, string>>();

            while (await csv.ReadAsync())
            {
                cancellationToken.ThrowIfCancellationRequested();
                var row = headers.ToDictionary(h => h, h => csv.GetField(h) ?? string.Empty, StringComparer.OrdinalIgnoreCase);
                rows.Add(row);
            }

            return rows;
        }

        private async Task<List<Dictionary<string, string>>> ReadExcelAsync(IFormFile file, CancellationToken cancellationToken)
        {
            using var stream = file.OpenReadStream();
            using var workbook = new XLWorkbook(stream);
            var sheet = workbook.Worksheet(1);
            var headers = sheet.Row(1).CellsUsed().Select(c => c.GetString()).ToList();
            var rows = new List<Dictionary<string, string>>();
            var currentRow = 2;

            while (!sheet.Row(currentRow).IsEmpty())
            {
                cancellationToken.ThrowIfCancellationRequested();
                var row = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                for (var i = 0; i < headers.Count; i++)
                {
                    row[headers[i]] = sheet.Cell(currentRow, i + 1).GetString();
                }
                rows.Add(row);
                currentRow++;
            }

            return rows;
        }

        private async Task<ImportValidationResultModel> ValidateRowsAsync(string entity, List<Dictionary<string, string>> rows, CancellationToken cancellationToken)
        {
            if (!TemplateColumns.TryGetValue(entity, out var columns))
            {
                throw new InvalidOperationException("Bu varlık türü için içe/dışa aktarım desteklenmiyor.");
            }

            var result = new ImportValidationResultModel
            {
                Entity = entity,
                RowCount = rows.Count,
                Preview = rows.Take(10).Select(x => new ImportPreviewRowModel { Values = x }).ToList()
            };

            foreach (var requiredColumn in columns)
            {
                if (rows.Any() && rows.Any(r => !r.ContainsKey(requiredColumn)))
                {
                    result.Errors.Add($"Missing column: {requiredColumn}");
                }
            }

            for (var index = 0; index < rows.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var row = rows[index];
                if (row.Values.Any(v => string.IsNullOrWhiteSpace(v)) && entity != "departments")
                {
                    result.Errors.Add($"Row {index + 2}: contains empty required values.");
                }
            }

            if (entity.Equals("offerings", StringComparison.OrdinalIgnoreCase))
            {
                var semesterNames = await _context.Semesters.Select(x => x.Name).ToListAsync(cancellationToken);
                foreach (var row in rows.Where(x => !semesterNames.Contains(x.GetValueOrDefault("semesterName", string.Empty))))
                {
                    result.Errors.Add($"Unknown semester: {row.GetValueOrDefault("semesterName", string.Empty)}");
                }
            }

            if (entity.Equals("courses", StringComparison.OrdinalIgnoreCase) || entity.Equals("student-groups", StringComparison.OrdinalIgnoreCase) || entity.Equals("instructors", StringComparison.OrdinalIgnoreCase))
            {
                var departmentCodes = await _context.Departments.Select(x => x.Code).ToListAsync(cancellationToken);
                foreach (var row in rows.Where(x => !departmentCodes.Contains(x.GetValueOrDefault("departmentCode", string.Empty))))
                {
                    result.Errors.Add($"Unknown departmentCode: {row.GetValueOrDefault("departmentCode", string.Empty)}");
                }
            }

            if (entity.Equals("offerings", StringComparison.OrdinalIgnoreCase))
            {
                var courseCodes = await _context.Courses.Select(x => x.Code).ToListAsync(cancellationToken);
                var instructorEmails = await _context.Instructors.Select(x => x.Email).ToListAsync(cancellationToken);
                var groupCodes = await _context.StudentGroups.Select(x => x.Code).ToListAsync(cancellationToken);

                foreach (var row in rows.Where(x => !courseCodes.Contains(x.GetValueOrDefault("courseCode", string.Empty))))
                {
                    result.Errors.Add($"Unknown courseCode: {row.GetValueOrDefault("courseCode", string.Empty)}");
                }

                foreach (var row in rows.Where(x => !instructorEmails.Contains(x.GetValueOrDefault("instructorEmail", string.Empty))))
                {
                    result.Errors.Add($"Unknown instructorEmail: {row.GetValueOrDefault("instructorEmail", string.Empty)}");
                }

                foreach (var row in rows.Where(x => !groupCodes.Contains(x.GetValueOrDefault("studentGroupCode", string.Empty))))
                {
                    result.Errors.Add($"Unknown studentGroupCode: {row.GetValueOrDefault("studentGroupCode", string.Empty)}");
                }
            }

            return result;
        }

        private async Task ApplyRowsAsync(string entity, List<Dictionary<string, string>> rows, CancellationToken cancellationToken)
        {
            switch (entity.ToLowerInvariant())
            {
                case "departments":
                    foreach (var row in rows)
                    {
                        _context.Departments.Add(new Entities.Department { Code = row["code"], Name = row["name"], Faculty = row.GetValueOrDefault("faculty", string.Empty) });
                    }
                    break;
                case "rooms":
                    foreach (var row in rows)
                    {
                        _context.Rooms.Add(new Entities.Room
                        {
                            Code = row["code"],
                            Name = row["name"],
                            Capacity = int.Parse(row["capacity"]),
                            RoomType = Enum.Parse<Entities.Enums.RoomType>(row["roomType"], true),
                            Building = row.GetValueOrDefault("building", string.Empty)
                        });
                    }
                    break;
                case "courses":
                    foreach (var row in rows)
                    {
                        var department = await _context.Departments.FirstAsync(x => x.Code == row["departmentCode"], cancellationToken);
                        _context.Courses.Add(new Entities.Course
                        {
                            Code = row["code"],
                            Name = row["name"],
                            HoursTheory = int.Parse(row["hoursTheory"]),
                            HoursLab = int.Parse(row["hoursLab"]),
                            RequiresLab = bool.Parse(row["requiresLab"]),
                            DepartmentId = department.Id
                        });
                    }
                    break;
                case "student-groups":
                    foreach (var row in rows)
                    {
                        var department = await _context.Departments.FirstAsync(x => x.Code == row["departmentCode"], cancellationToken);
                        _context.StudentGroups.Add(new Entities.StudentGroup
                        {
                            Code = row["code"],
                            Name = row["name"],
                            Year = int.Parse(row["year"]),
                            StudentCount = int.Parse(row["studentCount"]),
                            DepartmentId = department.Id
                        });
                    }
                    break;
                case "time-slots":
                    foreach (var row in rows)
                    {
                        _context.TimeSlots.Add(new Entities.TimeSlot
                        {
                            DayOfWeek = Enum.Parse<DayOfWeek>(row["dayOfWeek"], true),
                            StartTime = TimeSpan.Parse(row["startTime"], CultureInfo.InvariantCulture),
                            EndTime = TimeSpan.Parse(row["endTime"], CultureInfo.InvariantCulture),
                            SlotOrder = int.Parse(row["slotOrder"])
                        });
                    }
                    break;
                case "instructors":
                    foreach (var row in rows)
                    {
                        var department = await _context.Departments.FirstAsync(x => x.Code == row["departmentCode"], cancellationToken);
                        _context.Instructors.Add(new Entities.Instructor
                        {
                            Title = row["title"],
                            FirstName = row["firstName"],
                            LastName = row["lastName"],
                            Email = row["email"],
                            DepartmentId = department.Id
                        });
                    }
                    break;
                case "offerings":
                    foreach (var row in rows)
                    {
                        var course = await _context.Courses.FirstAsync(x => x.Code == row["courseCode"], cancellationToken);
                        var instructor = await _context.Instructors.FirstAsync(x => x.Email == row["instructorEmail"], cancellationToken);
                        var group = await _context.StudentGroups.FirstAsync(x => x.Code == row["studentGroupCode"], cancellationToken);
                        var semester = await _context.Semesters.FirstAsync(x => x.Name == row["semesterName"], cancellationToken);
                        _context.Offerings.Add(new Entities.Offering
                        {
                            CourseId = course.Id,
                            InstructorId = instructor.Id,
                            StudentGroupId = group.Id,
                            SemesterId = semester.Id,
                            WeeklySessionCount = int.Parse(row["weeklySessionCount"]),
                            SessionDurationSlots = int.Parse(row["sessionDurationSlots"]),
                            RequiredRoomType = Enum.Parse<Entities.Enums.RoomType>(row["requiredRoomType"], true),
                            MustBeConsecutive = bool.Parse(row["mustBeConsecutive"])
                        });
                    }
                    break;
                default:
                    throw new InvalidOperationException("Bu varlık türü için doğrudan içe aktarım henüz desteklenmiyor.");
            }

            await _context.SaveChangesAsync(cancellationToken);
        }

        private async Task<List<Dictionary<string, string>>> BuildExportRowsAsync(string entity, CancellationToken cancellationToken)
        {
            switch (entity.ToLowerInvariant())
            {
                case "departments":
                    return (await _context.Departments.ToListAsync(cancellationToken))
                        .Select(x => new Dictionary<string, string> { ["code"] = x.Code, ["name"] = x.Name, ["faculty"] = x.Faculty })
                        .ToList();
                case "courses":
                    return (await _context.Courses.Include(x => x.Department).ToListAsync(cancellationToken))
                        .Select(x => new Dictionary<string, string> { ["code"] = x.Code, ["name"] = x.Name, ["hoursTheory"] = x.HoursTheory.ToString(), ["hoursLab"] = x.HoursLab.ToString(), ["requiresLab"] = x.RequiresLab.ToString(), ["departmentCode"] = x.Department.Code })
                        .ToList();
                case "rooms":
                    return (await _context.Rooms.ToListAsync(cancellationToken))
                        .Select(x => new Dictionary<string, string> { ["code"] = x.Code, ["name"] = x.Name, ["capacity"] = x.Capacity.ToString(), ["roomType"] = x.RoomType.ToString(), ["building"] = x.Building })
                        .ToList();
                case "student-groups":
                    return (await _context.StudentGroups.Include(x => x.Department).ToListAsync(cancellationToken))
                        .Select(x => new Dictionary<string, string> { ["code"] = x.Code, ["name"] = x.Name, ["year"] = x.Year.ToString(), ["studentCount"] = x.StudentCount.ToString(), ["departmentCode"] = x.Department.Code })
                        .ToList();
                case "time-slots":
                    return (await _context.TimeSlots.ToListAsync(cancellationToken))
                        .Select(x => new Dictionary<string, string> { ["dayOfWeek"] = x.DayOfWeek.ToString(), ["startTime"] = x.StartTime.ToString(), ["endTime"] = x.EndTime.ToString(), ["slotOrder"] = x.SlotOrder.ToString() })
                        .ToList();
                case "instructors":
                    return (await _context.Instructors.Include(x => x.Department).ToListAsync(cancellationToken))
                        .Select(x => new Dictionary<string, string> { ["title"] = x.Title, ["firstName"] = x.FirstName, ["lastName"] = x.LastName, ["email"] = x.Email, ["departmentCode"] = x.Department.Code })
                        .ToList();
                case "offerings":
                    return (await _context.Offerings.Include(x => x.Course).Include(x => x.Instructor).Include(x => x.StudentGroup).Include(x => x.Semester).ToListAsync(cancellationToken))
                        .Select(x => new Dictionary<string, string>
                        {
                            ["courseCode"] = x.Course.Code,
                            ["instructorEmail"] = x.Instructor.Email,
                            ["studentGroupCode"] = x.StudentGroup.Code,
                            ["semesterName"] = x.Semester.Name,
                            ["weeklySessionCount"] = x.WeeklySessionCount.ToString(),
                            ["sessionDurationSlots"] = x.SessionDurationSlots.ToString(),
                            ["requiredRoomType"] = x.RequiredRoomType.ToString(),
                            ["mustBeConsecutive"] = x.MustBeConsecutive.ToString()
                        })
                        .ToList();
                default:
                    throw new InvalidOperationException("Bu varlık türü için dışa aktarım henüz desteklenmiyor.");
            }
        }

        private static (byte[] Content, string ContentType, string FileName) CreateFile(List<Dictionary<string, string>> rows, string entity, string format)
        {
            var normalizedFormat = string.IsNullOrWhiteSpace(format) ? "csv" : format.ToLowerInvariant();
            return normalizedFormat switch
            {
                "xlsx" or "excel" => CreateExcel(rows, entity),
                _ => CreateCsv(rows, entity)
            };
        }

        private static (byte[] Content, string ContentType, string FileName) CreateCsv(List<Dictionary<string, string>> rows, string entity)
        {
            using var stream = new MemoryStream();
            using var writer = new StreamWriter(stream);
            using var csv = new CsvWriter(writer, CultureInfo.InvariantCulture);
            var headers = rows.FirstOrDefault()?.Keys.ToList() ?? TemplateColumns.GetValueOrDefault(entity, Array.Empty<string>()).ToList();
            foreach (var header in headers)
            {
                csv.WriteField(header);
            }
            csv.NextRecord();
            foreach (var row in rows)
            {
                foreach (var header in headers)
                {
                    csv.WriteField(row.GetValueOrDefault(header, string.Empty));
                }
                csv.NextRecord();
            }
            writer.Flush();
            return (stream.ToArray(), "text/csv", $"{entity}.csv");
        }

        private static (byte[] Content, string ContentType, string FileName) CreateExcel(List<Dictionary<string, string>> rows, string entity)
        {
            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("Data");
            var headers = rows.FirstOrDefault()?.Keys.ToList() ?? TemplateColumns.GetValueOrDefault(entity, Array.Empty<string>()).ToList();
            for (var i = 0; i < headers.Count; i++)
            {
                sheet.Cell(1, i + 1).Value = headers[i];
            }

            for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
            {
                for (var colIndex = 0; colIndex < headers.Count; colIndex++)
                {
                    sheet.Cell(rowIndex + 2, colIndex + 1).Value = rows[rowIndex].GetValueOrDefault(headers[colIndex], string.Empty);
                }
            }

            sheet.Columns().AdjustToContents();
            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return (stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"{entity}.xlsx");
        }
    }
}
