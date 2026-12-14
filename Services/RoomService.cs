using Entities;
using Repositories;

namespace Services
{
    public class RoomService : IRoomService
    {
        private readonly IRoomRepository _repository;
        private readonly IFacultyService _facultyService;

        public RoomService(IRoomRepository repository, IFacultyService facultyService)
        {
            _repository = repository;
            _facultyService = facultyService;
        }

        public async Task<IEnumerable<Room>> GetAllAsync()
        {
            return await _repository.GetAllOrderedAsync();
        }

        public async Task<Room?> GetByIdAsync(int id)
        {
            return await _repository.GetByIdAsync(id);
        }

        public async Task<Room> CreateAsync(Room room)
        {
            // "Bina kaynağı fakülte": Building string'ini seçilen fakültenin adından türet.
            // Bu, benzersizlik eşleşmesinden ÖNCE yapılmalı (eşleşme Building'i kullanıyor).
            await ApplyBuildingFromFacultyAsync(room);

            // Soft-delete pattern: DB-level unique index (FacultyId, Building, RoomNumber).
            return await _repository.AddOrRestoreAsync(
                room,
                x => x.FacultyId == room.FacultyId
                  && x.Building == room.Building
                  && x.RoomNumber == room.RoomNumber);
        }

        public async Task<Room> UpdateAsync(int id, Room room)
        {
            var existing = await _repository.GetByIdAsync(id);
            if (existing == null)
                throw new KeyNotFoundException($"Room with id {id} not found.");

            existing.Code = room.Code;
            existing.Name = room.Name;
            existing.Capacity = room.Capacity;
            existing.RoomType = room.RoomType;
            existing.FacultyId = room.FacultyId;
            existing.RoomNumber = room.RoomNumber;
            // Building'i (güncellenen) fakülteden yeniden türet.
            await ApplyBuildingFromFacultyAsync(existing);

            return await _repository.UpdateAsync(existing);
        }

        public async Task DeleteAsync(int id)
        {
            var exists = await _repository.ExistsAsync(id);
            if (!exists)
                throw new KeyNotFoundException($"Room with id {id} not found.");

            await _repository.DeleteAsync(id);
        }

        // Building string'ini dersliğin fakültesinin adından doldurur (kolon maks 100 karakter).
        // Fakülte seçili değilse Building boş bırakılır. Building, solver (BUILDING_CHANGE),
        // benzersizlik indeksi ve import/export tarafından kullanıldığından her zaman tutarlı tutulur.
        private async Task ApplyBuildingFromFacultyAsync(Room room)
        {
            if (room.FacultyId.HasValue)
            {
                var faculty = await _facultyService.GetByIdAsync(room.FacultyId.Value);
                var name = faculty?.Name ?? string.Empty;
                room.Building = name.Length > 100 ? name.Substring(0, 100) : name;
            }
            else
            {
                room.Building = string.Empty;
            }
        }
    }
}
