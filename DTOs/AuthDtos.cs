// Backend/DTOs/AuthDto.cs
using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Backend.DTOs
{
    /// <summary>
    /// Registration DTO used for patient registration.
    /// We intentionally separate patient registration DTO from a generic register DTO
    /// because patients have additional fields stored in Patient table.
    /// </summary>
    /// 
    public class RegisterPatientDto
    {
        [Required, EmailAddress]
        public string Email { get; set; }

        // We'll accept either country code + phone OR email as unique identifiers.
        [Required]
        [RegularExpression(@"^\d{1,4}$", ErrorMessage = "Invalid country code")]
        public string CountryCode { get; set; }

        [Required]
        [RegularExpression(@"^\d{1,10}$", ErrorMessage = "Phone number must be up to 10 digits")]
        public string PhoneNumber { get; set; }

        [Required]
        [MinLength(8)]
        // enforce at least one uppercase and one special char from (&$#@)
        [RegularExpression(@"^(?=.{8,}$)(?=.*[A-Z])(?=.*[&$#@]).*$",
            ErrorMessage = "Password must be at least 8 chars, contain one uppercase and one special char from (&$#@).")]
        public string Password { get; set; }

        [Required]
        [Compare("Password", ErrorMessage = "Password and confirm password do not match")]
        public string ConfirmPassword { get; set; }

        [Required] public string FirstName { get; set; }
        [Required] public string LastName { get; set; }
        [Required] public DateTime DateOfBirth { get; set; }
        [Required][RegularExpression(@"^(Male|Female|Other)$", ErrorMessage = "Invalid gender")] public string Gender { get; set; }

        // Illness history to be stored in Patient table
        public string IllnessHistory { get; set; }

        // Picture file, optional. Controller will accept multipart/form-data.
        public IFormFile Picture { get; set; }
    }

    /// <summary>
    /// Login can accept either email or phone number in the Identifier field.
    /// If the string looks like an email it will login by email, otherwise by phone.
    /// </summary>
    public class LoginDto
    {
        [Required] public string Identifier { get; set; } // email or phone (include countrycode if phone)
        [Required] public string Password { get; set; }
    }

    /// <summary>
    /// Response returned after successful login/register.
    /// Contains JWT token, role and basic user info.
    /// </summary>
    public class AuthResponseDto
    {
        public string Token { get; set; }
        public string Email { get; set; }
        public string Role { get; set; }
        public string UserId { get; set; }
        // optional: expose picture url if needed by UI
        public string PictureUrl { get; set; }
    }

    /// <summary>
    /// Remote existence check response.
    /// </summary>
    public class ExistsResponseDto
    {
        public bool Exists { get; set; }
    }
}
