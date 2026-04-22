namespace RPSSL.Core.Common;

public static class Constants
{
    public static class ValidationErrorCodes
    {
        public static class Registration
        {
            public const string UsernameTaken = "UsernameInUse";
            public const string UsernameTooShort = "UsernameTooShort";
            public const string UsernameTooLong = "UsernameTooLong";
            public const string UsernameRequired = "UsernameRequired";
            
            public const string InvalidEmail = "InvalidEmail";
            public const string RequiredEmail = "RequiredEmail";
            public const string EmailTaken = "EmailInUse";
            
            public const string InvalidPassword = "InvalidPassword";
            public const string RequiredPassword = "RequiredPassword";
            public const string PasswordTooShort = "PasswordTooShort";
            public const string PasswordTooSimple = "PasswordTooSimple";
            
            public const string ConfirmPasswordNotEqualToPassword = "ConfirmPasswordNotEqualToPassword";
            
            public const string FirstNameTooShort = "FirstNameTooShort";
            public const string FirstNameTooLong = "FirstNameTooLong";
            
            public const string LastNameTooShort = "LastNameTooShort";
            public const string LastNameTooLong = "LastNameTooLong";
        }
    }
}