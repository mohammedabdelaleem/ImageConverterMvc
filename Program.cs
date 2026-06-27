using ImageConverterMvc.Services;
using ImageConverterMvc.Services.Contracts;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddScoped<IImageInspector, ImageInspector>();
builder.Services.AddScoped<IOcrService, TesseractOcrService>();
builder.Services.AddScoped<IImageExportService, WordImageExportService>();
builder.Services.AddScoped<IImageExportService, ExcelImageExportService>();
builder.Services.AddScoped<IImageExportService, PdfImageExportService>();
builder.Services.AddScoped<IImageConversionService, ImageConversionService>();
builder.Services.Configure<IISServerOptions>(options =>
{
    options.MaxRequestBodySize = 16 * 1024 * 1024;
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
