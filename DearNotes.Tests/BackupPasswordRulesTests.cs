using DearNotes.Models;

namespace DearNotes.Tests
{
    public sealed class BackupPasswordRulesTests
    {
        [Theory]
        [InlineData("", "")]
        [InlineData("1234567", "1234567")]
        [InlineData("         ", "         ")]
        [InlineData("12345678", "12345679")]
        public void Validate_WithWeakOrDifferentPassword_ReturnsProblem(
            string password,
            string confirmation)
        {
            Assert.NotNull(BackupPasswordRules.Validate(password, confirmation));
        }

        [Fact]
        public void Validate_WithMatchingPassword_ReturnsNull()
        {
            Assert.Null(BackupPasswordRules.Validate("12345678", "12345678"));
        }
    }
}
