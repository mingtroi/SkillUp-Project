using FluentValidation;
using SkillUp.Application.DTOs;
using System.Text.RegularExpressions;

namespace SkillUp.Api.Validators
{
    public class CreateUserDtoValidator : AbstractValidator<CreateUserDto>
    {
        public CreateUserDtoValidator()
        {
            RuleFor(x => x.FullName)
                .NotEmpty().WithMessage("Họ tên không được để trống")
                .MaximumLength(200).WithMessage("Họ tên không được vượt quá 200 ký tự");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Email không được để trống")
                .EmailAddress().WithMessage("Email không hợp lệ")
                .Matches(new Regex(@"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$"))
                .WithMessage("Email không hợp lệ. Domain phải có định dạng hợp lệ (ví dụ: example.com)")
                .MaximumLength(255).WithMessage("Email không được vượt quá 255 ký tự");

            //RuleFor(x => x.Password)
            //    .NotEmpty().WithMessage("Mật khẩu không được để trống")
            //    .MinimumLength(6).WithMessage("Mật khẩu phải có ít nhất 6 ký tự")
            //    .MaximumLength(100).WithMessage("Mật khẩu không được vượt quá 100 ký tự");

            //RuleFor(x => x.Phone)
            //    .NotEmpty().WithMessage("Số điện thoại không được để trống")
            //    .Matches(new Regex(@"^[0-9]{10}$")).WithMessage("Số điện thoại phải đúng 10 số");

            //RuleFor(x => x.Location)
            //    .NotEmpty().WithMessage("Địa chỉ không được để trống")
            //    .MaximumLength(500).WithMessage("Địa chỉ không được vượt quá 500 ký tự")
            //    .When(x => !string.IsNullOrEmpty(x.Location));

            //RuleFor(x => x.DateOfBirth)
            //    .NotEmpty().WithMessage("Ngày sinh không được để trống")
            //    .LessThan(DateTime.Today).WithMessage("Ngày sinh phải nhỏ hơn ngày hiện tại")
            //    .Must(dob => dob.HasValue && UserValidationHelper.CalculateAge(dob.Value) >= 18)
            //    .WithMessage("Người dùng phải trên 18 tuổi");

            RuleFor(x => x.Gender)
                .Must(g => string.IsNullOrEmpty(g) || new[] { "Male", "Female", "Other" }.Contains(g))
                .WithMessage("Giới tính phải là Male, Female hoặc Other")
                .When(x => !string.IsNullOrEmpty(x.Gender));

            RuleFor(x => x.LevelId)
                .GreaterThan(0).WithMessage("LevelId phải lớn hơn 0")
                .When(x => x.LevelId.HasValue);

            RuleFor(x => x.RoleIds)
                .NotEmpty().WithMessage("Phải có ít nhất 1 role")
                .Must(roleIds => roleIds.All(id => id > 0)).WithMessage("Tất cả RoleId phải lớn hơn 0");
        }
    }

    public class UpdateUserDtoValidator : AbstractValidator<UpdateUserDto>
    {
        public UpdateUserDtoValidator()
        {
            RuleFor(x => x.FullName)
                .NotEmpty().WithMessage("Họ tên không được để trống")
                .MaximumLength(200).WithMessage("Họ tên không được vượt quá 200 ký tự");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Email không được để trống")
                .EmailAddress().WithMessage("Email không hợp lệ")
                .MaximumLength(255).WithMessage("Email không được vượt quá 255 ký tự");

            RuleFor(x => x.Phone)
                .Matches(new Regex(@"^[0-9]{10}$")).WithMessage("Số điện thoại phải đúng 10 số")
                .When(x => !string.IsNullOrEmpty(x.Phone));

            RuleFor(x => x.Location)
                .MaximumLength(500).WithMessage("Địa chỉ không được vượt quá 500 ký tự")
                .When(x => !string.IsNullOrEmpty(x.Location));

            RuleFor(x => x.DateOfBirth)
                .LessThan(DateTime.Today).WithMessage("Ngày sinh phải nhỏ hơn ngày hiện tại")
                .Must(dob => !dob.HasValue || UserValidationHelper.CalculateAge(dob.Value) >= 18)
                .WithMessage("Người dùng phải trên 18 tuổi")
                .When(x => x.DateOfBirth.HasValue);

            RuleFor(x => x.Gender)
                .Must(g => string.IsNullOrEmpty(g) || new[] { "Male", "Female", "Other" }.Contains(g))
                .WithMessage("Giới tính phải là Male, Female hoặc Other")
                .When(x => !string.IsNullOrEmpty(x.Gender));

            RuleFor(x => x.LevelId)
                .GreaterThan(0).WithMessage("LevelId phải lớn hơn 0")
                .When(x => x.LevelId.HasValue);

            RuleFor(x => x.RoleIds)
                .Must(roleIds => roleIds == null || roleIds.All(id => id > 0))
                .WithMessage("Tất cả RoleId phải lớn hơn 0")
                .When(x => x.RoleIds != null && x.RoleIds.Any());
        }
    }

    public class UpdateUserRoleDtoValidator : AbstractValidator<UpdateUserRoleDto>
    {
        public UpdateUserRoleDtoValidator()
        {
            RuleFor(x => x.RoleIds)
                .NotEmpty().WithMessage("Phải có ít nhất 1 role")
                .Must(roleIds => roleIds.All(id => id > 0)).WithMessage("Tất cả RoleId phải lớn hơn 0");
        }
    }

    public class UpdateUserWithAvatarRequestValidator : AbstractValidator<UpdateUserWithAvatarRequest>
    {
        public UpdateUserWithAvatarRequestValidator()
        {
            RuleFor(x => x.FullName)
                .NotEmpty().WithMessage("Họ tên không được để trống")
                .MaximumLength(200).WithMessage("Họ tên không được vượt quá 200 ký tự");

            RuleFor(x => x.Phone)
                .Matches(new Regex(@"^[0-9]{10}$")).WithMessage("Số điện thoại phải đúng 10 số")
                .When(x => !string.IsNullOrEmpty(x.Phone));

            RuleFor(x => x.Location)
                .MaximumLength(500).WithMessage("Địa chỉ không được vượt quá 500 ký tự")
                .When(x => !string.IsNullOrEmpty(x.Location));

            RuleFor(x => x.DateOfBirth)
                .LessThan(DateTime.Today).WithMessage("Ngày sinh phải nhỏ hơn ngày hiện tại")
                .Must(dob => !dob.HasValue || UserValidationHelper.CalculateAge(dob.Value) >= 18)
                .WithMessage("Người dùng phải trên 18 tuổi")
                .When(x => x.DateOfBirth.HasValue);

            RuleFor(x => x.Gender)
                .Must(g => string.IsNullOrEmpty(g) || new[] { "Male", "Female", "Other" }.Contains(g))
                .WithMessage("Giới tính phải là Male, Female hoặc Other")
                .When(x => !string.IsNullOrEmpty(x.Gender));
        }
    }

    public class UpdateMyProfileDtoValidator : AbstractValidator<UpdateMyProfileDto>
    {
        public UpdateMyProfileDtoValidator()
        {
            RuleFor(x => x.FullName)
                .NotEmpty().WithMessage("Họ tên không được để trống")
                .MaximumLength(200).WithMessage("Họ tên không được vượt quá 200 ký tự");

            RuleFor(x => x.Phone)
                .Matches(new Regex(@"^[0-9]{10}$")).WithMessage("Số điện thoại phải đúng 10 số")
                .When(x => !string.IsNullOrEmpty(x.Phone));

            RuleFor(x => x.Location)
                .MaximumLength(500).WithMessage("Địa chỉ không được vượt quá 500 ký tự")
                .When(x => !string.IsNullOrEmpty(x.Location));

            RuleFor(x => x.DateOfBirth)
                .LessThan(DateTime.Today).WithMessage("Ngày sinh phải nhỏ hơn ngày hiện tại")
                .Must(dob => !dob.HasValue || UserValidationHelper.CalculateAge(dob.Value) >= 18)
                .WithMessage("Người dùng phải trên 18 tuổi")
                .When(x => x.DateOfBirth.HasValue);

            RuleFor(x => x.Gender)
                .Must(g => string.IsNullOrEmpty(g) || new[] { "Male", "Female", "Other" }.Contains(g))
                .WithMessage("Giới tính phải là Male, Female hoặc Other")
                .When(x => !string.IsNullOrEmpty(x.Gender));
        }
    }

    public static class UserValidationHelper
    {
        public static int CalculateAge(DateTime dateOfBirth)
        {
            var today = DateTime.Today;
            var age = today.Year - dateOfBirth.Year;
            if (dateOfBirth.Date > today.AddYears(-age)) age--;
            return age;
        }
    }
}

