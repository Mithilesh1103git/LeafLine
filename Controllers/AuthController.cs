using LeafLine.Models;
using LeafLine.Models.Database;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace LeafLine.Controllers;

public class AuthController : Controller
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;

    public AuthController(SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager)
    {
        _signInManager = signInManager;
        _userManager = userManager;
    }

    // Accepts the page the shopper was sent from, so they return there after signing in.
    public IActionResult UserLogin(string? returnUrl = null)
    {
        return View("Login", new LoginViewModel { ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View("Login", model);

        // This assumes registration sets UserName to the email address.
        var result = await _signInManager.PasswordSignInAsync(
            model.Email,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            Console.WriteLine($"Login Success for user {model.Email}");
            if (Url.IsLocalUrl(model.ReturnUrl))
                return LocalRedirect(model.ReturnUrl!);

            return RedirectToAction("Index", "Shopping");
        }

        ModelState.AddModelError("", "Invalid email or password.");
        return View("Login", model);
    }

    public IActionResult ForgotPassword()
    {
        return View();
    }

    public IActionResult UserSignUp()
    {
        return View(new RegisterViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UserSignUp(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var email = model.Email.Trim();
        var firstName = model.FirstName.Trim();
        var lastName = model.LastName.Trim();

        // Public sign-up never assigns an administrator role; roles are not set here.
        var user = new ApplicationUser
        {
            UserName = email,          // login uses the email address as the username
            Email = email,
            EmailID = email,           // required by the current database schema
            FirstName = firstName,
            LastName = lastName,
            Name = $"{firstName} {lastName}",
            DisplayName = firstName
        };

        var result = await _userManager.CreateAsync(user, model.Password);

        if (result.Succeeded)
        {
            var roleResult = await _userManager.AddToRoleAsync(user, AppRoles.Shopper);
            if (!roleResult.Succeeded)
            {
                ModelState.AddModelError(string.Empty, "Your account was created but could not be set up. Please contact the store.");
                return View(model);
            }

            await _signInManager.SignInAsync(user, isPersistent: false);

            if (Url.IsLocalUrl(model.ReturnUrl))
                return LocalRedirect(model.ReturnUrl!);

            return RedirectToAction("Index", "Home");
        }

        foreach (var error in result.Errors)
        {
            // Duplicate-account errors are shown on the email field; everything else as a form-level message.
            if (error.Code is "DuplicateUserName" or "DuplicateEmail")
                ModelState.AddModelError(nameof(RegisterViewModel.Email), "An account with this email address already exists.");
            else if (error.Code.StartsWith("Password", StringComparison.Ordinal))
                ModelState.AddModelError(nameof(RegisterViewModel.Password), error.Description);
            else
                ModelState.AddModelError(string.Empty, error.Description);
        }

        return View(model);
    }

    // Sign-out is a POST so that another site cannot sign the shopper out with a plain link.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult RoleCheck()
    {
        //Currently no checks, so only failed role check redirect implemented
        return RedirectToAction(controllerName: "Auth", actionName: "UserLogin");
    }
}
