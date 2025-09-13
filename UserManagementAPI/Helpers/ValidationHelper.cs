using System.ComponentModel.DataAnnotations;

namespace UserManagementAPI.Helpers
{
    public static class ValidationHelper
    {
        public static (bool IsValid, List<string> Errors) ValidateModel<T>(T model) where T : class
        {
            var validationResults = new List<ValidationResult>();
            var validationContext = new ValidationContext(model);
            
            bool isValid = Validator.TryValidateObject(model, validationContext, validationResults, true);
            
            var errors = validationResults.Select(vr => vr.ErrorMessage ?? "Unknown validation error").ToList();
            
            return (isValid, errors);
        }
    }
}