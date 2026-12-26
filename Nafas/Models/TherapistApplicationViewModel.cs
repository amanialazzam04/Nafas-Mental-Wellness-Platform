using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Nafas.Models;

public sealed class TherapistApplicationViewModel
{
    [BindNever]
    public string AccountName { get; set; } = string.Empty;

    [BindNever]
    public string AccountEmail { get; set; } = string.Empty;

    [BindNever]
    public string CurrentStatus { get; set; } = "Not submitted";

    [BindNever]
    public string? ReviewNotes { get; set; }

    [BindNever]
    public DateTime? ReviewDate { get; set; }

    [BindNever]
    public string? PageNotice { get; set; }

    [BindNever]
    public bool CanSubmit { get; set; }

    [BindNever]
    public IReadOnlyList<TherapistApplicationDocumentViewModel> Documents { get; set; } = [];

    [BindNever]
    public IReadOnlyList<TherapistApplicationStatusHistoryViewModel> ApplicationHistory { get; set; } = [];

    [Required(ErrorMessage = "Enter your professional title.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Professional title must be between 2 and 100 characters.")]
    public string ProfessionalTitle { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter your specialization.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "Specialization must be between 2 and 120 characters.")]
    public string Specialization { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a summary of your professional experience.")]
    [StringLength(1500, MinimumLength = 10, ErrorMessage = "Experience summary must be between 10 and 1500 characters.")]
    public string ExperienceSummary { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter your professional biography.")]
    [StringLength(3000, MinimumLength = 20, ErrorMessage = "Biography must be between 20 and 3000 characters.")]
    public string Biography { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the languages you use in consultations.")]
    [StringLength(300, MinimumLength = 2, ErrorMessage = "Languages must not exceed 300 characters.")]
    public string Languages { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choose your consultation format.")]
    [StringLength(200)]
    public string ConsultationFormats { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "Clinic location must not exceed 300 characters.")]
    public string? ClinicLocation { get; set; }

    [Required(ErrorMessage = "Enter your years of professional experience.")]
    [Range(0, 80, ErrorMessage = "Years of experience must be between 0 and 80.")]
    public int? YearsExperience { get; set; }

    [StringLength(30, ErrorMessage = "Phone number must not exceed 30 characters.")]
    public string? Phone { get; set; }

    [Required(ErrorMessage = "Enter the name of your academic qualification.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "Qualification name must be between 2 and 200 characters.")]
    public string QualificationName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the university or awarding institution.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "Institution name must be between 2 and 200 characters.")]
    public string QualificationInstitution { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the license issuing organization.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "Issuing organization must be between 2 and 200 characters.")]
    public string LicenseIssuingOrganization { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter your license or registration number.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "License reference must be between 2 and 100 characters.")]
    public string LicenseReference { get; set; } = string.Empty;

    [Required(ErrorMessage = "Upload a profile photo.")]
    public IFormFile? ProfilePhoto { get; set; }

    [Required(ErrorMessage = "Upload your university qualification document.")]
    public IFormFile? QualificationFile { get; set; }

    [Required(ErrorMessage = "Upload your professional license document.")]
    public IFormFile? LicenseFile { get; set; }

    [Required(ErrorMessage = "Upload your CV.")]
    public IFormFile? CvFile { get; set; }

    public List<IFormFile> SpecializationCertificates { get; set; } = [];

    public List<IFormFile> ExperienceCertificates { get; set; } = [];

    public List<IFormFile> SupportingDocuments { get; set; } = [];
}

public sealed record TherapistApplicationDocumentViewModel(int CredentialId, string CredentialName, string FileName);
public sealed record TherapistApplicationStatusHistoryViewModel(int ApplicationNumber, string Status, DateTime ChangedAt, string? ReviewNotes);
