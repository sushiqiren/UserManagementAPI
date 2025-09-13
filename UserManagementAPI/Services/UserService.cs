using UserManagementAPI.Models;
using System.Collections.Concurrent;

namespace UserManagementAPI.Services
{
    public interface IUserService
    {
        Task<IEnumerable<User>> GetAllUsersAsync();
        Task<User?> GetUserByIdAsync(int id);
        Task<User> CreateUserAsync(User user);
        Task<User?> UpdateUserAsync(int id, User user);
        Task<bool> DeleteUserAsync(int id);
        Task<bool> EmailExistsAsync(string email, int? excludeUserId = null);
    }

    public class UserService : IUserService
    {
        // Thread-safe dictionary for O(1) lookups
        private readonly ConcurrentDictionary<int, User> _users = new();
        
        // Thread-safe email index for uniqueness checks
        private readonly ConcurrentDictionary<string, int> _emailIndex = new();
        
        private int _nextId = 1;

        public UserService()
        {
            // Initialize with sample data
            var sampleUsers = new[]
            {
                new User { Id = 1, FirstName = "John", LastName = "Doe", Email = "john.doe@example.com", DateCreated = DateTime.UtcNow },
                new User { Id = 2, FirstName = "Jane", LastName = "Smith", Email = "jane.smith@example.com", DateCreated = DateTime.UtcNow },
                new User { Id = 3, FirstName = "Bob", LastName = "Johnson", Email = "bob.johnson@example.com", DateCreated = DateTime.UtcNow }
            };

            foreach (var user in sampleUsers)
            {
                _users.TryAdd(user.Id, user);
                _emailIndex.TryAdd(user.Email.ToLowerInvariant(), user.Id);
            }

            _nextId = 4;
        }

        public Task<IEnumerable<User>> GetAllUsersAsync()
        {
            var users = _users.Values.OrderBy(u => u.Id).ToList();
            return Task.FromResult<IEnumerable<User>>(users);
        }

        public Task<User?> GetUserByIdAsync(int id)
        {
            _users.TryGetValue(id, out var user);
            return Task.FromResult(user);
        }

        public async Task<User> CreateUserAsync(User user)
        {
            if (user == null)
                throw new ArgumentNullException(nameof(user));

            // Check for email uniqueness
            if (await EmailExistsAsync(user.Email))
                throw new InvalidOperationException($"A user with email '{user.Email}' already exists.");

            // Thread-safe ID assignment
            user.Id = Interlocked.Increment(ref _nextId);
            user.DateCreated = DateTime.UtcNow;
            user.DateUpdated = null;

            // Add to both collections atomically
            if (!_users.TryAdd(user.Id, user))
                throw new InvalidOperationException("Failed to create user due to ID conflict.");

            if (!_emailIndex.TryAdd(user.Email.ToLowerInvariant(), user.Id))
            {
                // Rollback user creation if email index fails
                _users.TryRemove(user.Id, out _);
                throw new InvalidOperationException("Failed to create user due to email conflict.");
            }

            return user;
        }

        public async Task<User?> UpdateUserAsync(int id, User updatedUser)
        {
            if (updatedUser == null)
                throw new ArgumentNullException(nameof(updatedUser));

            if (!_users.TryGetValue(id, out var existingUser))
                return null;

            // Check email uniqueness (excluding current user)
            if (await EmailExistsAsync(updatedUser.Email, id))
                throw new InvalidOperationException($"A user with email '{updatedUser.Email}' already exists.");

            // Create updated user object
            var newUser = new User
            {
                Id = existingUser.Id,
                FirstName = updatedUser.FirstName,
                LastName = updatedUser.LastName,
                Email = updatedUser.Email,
                DateCreated = existingUser.DateCreated,
                DateUpdated = DateTime.UtcNow
            };

            // Update email index if email changed
            var oldEmailKey = existingUser.Email.ToLowerInvariant();
            var newEmailKey = updatedUser.Email.ToLowerInvariant();

            if (oldEmailKey != newEmailKey)
            {
                // Add new email first
                if (!_emailIndex.TryAdd(newEmailKey, id))
                    throw new InvalidOperationException("Failed to update user due to email conflict.");

                // Update user
                if (!_users.TryUpdate(id, newUser, existingUser))
                {
                    // Rollback email index if user update fails
                    _emailIndex.TryRemove(newEmailKey, out _);
                    throw new InvalidOperationException("Failed to update user.");
                }

                // Remove old email
                _emailIndex.TryRemove(oldEmailKey, out _);
            }
            else
            {
                // Just update user if email didn't change
                if (!_users.TryUpdate(id, newUser, existingUser))
                    throw new InvalidOperationException("Failed to update user.");
            }

            return newUser;
        }

        public Task<bool> DeleteUserAsync(int id)
        {
            if (_users.TryRemove(id, out var removedUser))
            {
                // Remove from email index
                _emailIndex.TryRemove(removedUser.Email.ToLowerInvariant(), out _);
                return Task.FromResult(true);
            }

            return Task.FromResult(false);
        }

        public Task<bool> EmailExistsAsync(string email, int? excludeUserId = null)
        {
            if (string.IsNullOrWhiteSpace(email))
                return Task.FromResult(false);

            var emailKey = email.ToLowerInvariant();
            
            if (_emailIndex.TryGetValue(emailKey, out var existingUserId))
            {
                // If we're excluding a specific user ID (for updates), check if it's different
                return Task.FromResult(excludeUserId == null || existingUserId != excludeUserId);
            }

            return Task.FromResult(false);
        }
    }
}
