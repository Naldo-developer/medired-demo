using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MediRed.Pages;
public class IndexModel : PageModel
{
    public IActionResult OnGet() => RedirectToPage(User.IsInRole("Doctor") ? "/Doctor/Compartidos" : "/Paciente/Historial");
}
