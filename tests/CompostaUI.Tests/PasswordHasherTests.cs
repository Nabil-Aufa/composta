using Composta.Services;

namespace Composta.UITests
{
    public class PasswordHasherTests
    {
        [Fact]
        public void Hash_DoesNotContainPlainPassword_AndVerifies()
        {
            string hash = PasswordHasher.Hash("rahasia123");

            Assert.StartsWith("pbkdf2-sha256$100000$", hash);
            Assert.DoesNotContain("rahasia123", hash);
            Assert.True(PasswordHasher.Verify("rahasia123", hash));
            Assert.False(PasswordHasher.Verify("rahasia124", hash));
            Assert.False(PasswordHasher.Verify("RAHASIA123", hash));
        }

        [Fact]
        public void Hash_UsesRandomSalt()
        {
            Assert.NotEqual(PasswordHasher.Hash("rahasia123"), PasswordHasher.Hash("rahasia123"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("plain-text")]
        [InlineData("md5$1$abc$def")]
        [InlineData("pbkdf2-sha256$0$AAAA$AAAA")]
        [InlineData("pbkdf2-sha256$100000$bukan-base64$###")]
        public void Verify_InvalidStoredHash_ReturnsFalse(string? stored)
        {
            Assert.False(PasswordHasher.Verify("rahasia123", stored));
        }

        [Theory]
        [InlineData("composta123", "pbkdf2-sha256$100000$3+H9x1Fp7StW7an042YnuA==$Kw6CjKxYI/pTohz/5knGUT2SNlZWniRLjDkZChB2poA=")]
        [InlineData("demo1234", "pbkdf2-sha256$100000$SOk87zMNQTcGyWH/OL572Q==$b82W3DNtjp/qrGj+oy1OiagLMq0nFImzXgNawYAso5s=")]
        public void Verify_SeedDemoAccounts(string password, string stored)
        {
            Assert.True(PasswordHasher.Verify(password, stored));
        }
    }
}
