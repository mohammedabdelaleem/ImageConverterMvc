using System.Diagnostics;
using ImageConverterMvc.Models;
using ImageConverterMvc.Services.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace ImageConverterMvc.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly IImageConversionService _conversionService;

    public HomeController(
        ILogger<HomeController> logger,
        IImageConversionService conversionService)
    {
        _logger = logger;
        _conversionService = conversionService;
    }

    public IActionResult Index()
    {
        return View(new ConversionViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(16 * 1024 * 1024)]
    public async Task<IActionResult> Convert(IFormFile? image, string[] selectedFormats, CancellationToken cancellationToken)
    {
        var model = new ConversionViewModel
        {
            SelectedFormats = selectedFormats.Length == 0 ? [] : selectedFormats
        };

        if (image is null)
        {
            model.ErrorMessage = "Please choose an image before converting.";
            return View("Index", model);
        }

        var formats = selectedFormats
            .Select(value => Enum.TryParse<ExportFormat>(value, ignoreCase: true, out var format) ? format : (ExportFormat?)null)
            .Where(format => format.HasValue)
            .Select(format => format!.Value)
            .ToArray();

        try
        {
            var exportedFile = await _conversionService.ConvertAsync(image, formats, cancellationToken);
            return File(exportedFile.Content, exportedFile.ContentType, exportedFile.FileName);
        }
        catch (InvalidOperationException exception)
        {
            model.ErrorMessage = exception.Message;
            return View("Index", model);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Image conversion failed.");
            model.ErrorMessage = "The image could not be converted. Please try another image.";
            return View("Index", model);
        }
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
