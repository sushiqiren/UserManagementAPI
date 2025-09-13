using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace UserManagementAPI.DTOs
{
    public class CreateUserDto
    {
        [Required(ErrorMessage = "First name is required.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "First name must be between 2 and 50 characters.")]
        [RegularExpression(@"^[a-zA-Z\s'-]+$", ErrorMessage = "First name can only contain letters, spaces, hyphens, and apostrophes.")]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Last name is required.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Last name must be between 2 and 50 characters.")]
        [RegularExpression(@"^[a-zA-Z\s'-]+$", ErrorMessage = "Last name can only contain letters, spaces, hyphens, and apostrophes.")]
        public string LastName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email address is required.")]
        [EmailAddress(ErrorMessage = "Please provide a valid email address.")]
        [StringLength(100, ErrorMessage = "Email address cannot exceed 100 characters.")]
        public string Email { get; set; } = string.Empty;

        // Custom validation method
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            var results = new List<ValidationResult>();

            // Check for whitespace-only names
            if (string.IsNullOrWhiteSpace(FirstName))
            {
                results.Add(new ValidationResult("First name cannot be empty or contain only whitespace.", new[] { nameof(FirstName) }));
            }

            if (string.IsNullOrWhiteSpace(LastName))
            {
                results.Add(new ValidationResult("Last name cannot be empty or contain only whitespace.", new[] { nameof(LastName) }));
            }

            if (string.IsNullOrWhiteSpace(Email))
            {
                results.Add(new ValidationResult("Email cannot be empty or contain only whitespace.", new[] { nameof(Email) }));
            }

            // Additional email domain validation (optional - can be customized)
            if (!string.IsNullOrWhiteSpace(Email) && !IsValidEmailDomain(Email))
            {
                results.Add(new ValidationResult("Email domain is not allowed.", new[] { nameof(Email) }));
            }

            return results;
        }

        private static bool IsValidEmailDomain(string email)
        {
            // Basic domain validation - you can expand this with a blacklist/whitelist
            try
            {
                var domain = email.Split('@')[1].ToLowerInvariant();
                
                // Block obviously fake domains
                var blockedDomains = new[] { "test.com", "example.com", "fake.com", "invalid.com" };
                return !blockedDomains.Contains(domain);
            }
            catch
            {
                return false;
            }
        }
    }

    public class UpdateUserDto : IValidatableObject
    {
        [Required(ErrorMessage = "First name is required.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "First name must be between 2 and 50 characters.")]
        [RegularExpression(@"^[a-zA-Z\s'-]+$", ErrorMessage = "First name can only contain letters, spaces, hyphens, and apostrophes.")]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Last name is required.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Last name must be between 2 and 50 characters.")]
        [RegularExpression(@"^[a-zA-Z\s'-]+$", ErrorMessage = "Last name can only contain letters, spaces, hyphens, and apostrophes.")]
        public string LastName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email address is required.")]
        [EmailAddress(ErrorMessage = "Please provide a valid email address.")]
        [StringLength(100, ErrorMessage = "Email address cannot exceed 100 characters.")]
        public string Email { get; set; } = string.Empty;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            var results = new List<ValidationResult>();

            // Check for whitespace-only names
            if (string.IsNullOrWhiteSpace(FirstName))
            {
                results.Add(new ValidationResult("First name cannot be empty or contain only whitespace.", new[] { nameof(FirstName) }));
            }

            if (string.IsNullOrWhiteSpace(LastName))
            {
                results.Add(new ValidationResult("Last name cannot be empty or contain only whitespace.", new[] { nameof(LastName) }));
            }

            if (string.IsNullOrWhiteSpace(Email))
            {
                results.Add(new ValidationResult("Email cannot be empty or contain only whitespace.", new[] { nameof(Email) }));
            }

            return results;
        }
    }
}
