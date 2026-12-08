
using System.Linq;
using System.Reflection;
using MediCare.Web.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace MediCare.Tests
{
    public class AppointmentControllerTests
    {
        [Fact]
        public void Controller_ShouldRequireAuthorization()
        {
            var controller = typeof(AppointmentController);

            var authorization = controller
                .GetCustomAttribute<AuthorizeAttribute>();

            Assert.NotNull(authorization);

            var roles = authorization!.Roles!.Split(',');

            Assert.Contains("Admin", roles);
            Assert.Contains("Doctor", roles);
            Assert.Contains("Patient", roles);
        }

        [Theory]
        [InlineData("create", "Patient")]
        [InlineData("cancel", null)]
        [InlineData("reschedule", null)]
        [InlineData("update-status", "Doctor")]
        public void PostActions_ShouldBeProtected(
            string route,
            string? requiredRole)
        {
            var action = Assert.Single(
                typeof(AppointmentController)
                    .GetMethods()
                    .Where(m => m
                        .GetCustomAttributes<HttpPostAttribute>()
                        .Any(a => a.Template == route)));

            var antiForgery = action
                .GetCustomAttribute<ValidateAntiForgeryTokenAttribute>();

            Assert.NotNull(antiForgery);

            Assert.Null(action
                .GetCustomAttribute<AllowAnonymousAttribute>());

            if (requiredRole != null)
            {
                var authorization = action
                    .GetCustomAttribute<AuthorizeAttribute>();

                Assert.NotNull(authorization);

                Assert.Equal(
                    requiredRole,
                    authorization!.Roles);
            }
        }
    }
}
