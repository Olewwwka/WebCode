using FileService.Application.UseCases.Commands;
using FileService.Core.Constants;
using FluentValidation;

namespace FileService.Application.Validators;

public class GenerateUploadUrlCommandValidator : AbstractValidator<GenerateUploadUrlCommand>
{
    public GenerateUploadUrlCommandValidator()
    {
        RuleFor(x => x.FileName)
            .NotEmpty()
            .WithMessage("File name is required")
            .MaximumLength(ValidationConstants.MaxFileNameLength)
            .WithMessage($"File name must not exceed {ValidationConstants.MaxFileNameLength} characters")
            .Must(fileName => !fileName.Any(c => ValidationConstants.InvalidFileNameChars.Contains(c)))
            .WithMessage("File name contains invalid characters");

        RuleFor(x => x.FilePath)
            .NotEmpty()
            .WithMessage("File path is required")
            .MaximumLength(ValidationConstants.MaxFilePathLength)
            .WithMessage($"File path must not exceed {ValidationConstants.MaxFilePathLength} characters")
            .Must(path => !path.Contains(".."))
            .WithMessage("File path cannot contain relative path segments");

        RuleFor(x => x.FileSize)
            .GreaterThanOrEqualTo(0)
            .WithMessage("File size must be greater than or equal to 0")
            .LessThanOrEqualTo(ValidationConstants.DefaultMaxFileSize)
            .WithMessage($"File size must not exceed {ValidationConstants.DefaultMaxFileSize} bytes");

        RuleFor(x => x.ProjectId)
            .NotEmpty()
            .WithMessage("Project ID is required");

        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required");

        RuleFor(x => x.Overwrite)
            .NotNull();
    }
}

