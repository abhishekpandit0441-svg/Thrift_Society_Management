using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using System.IO;
using System.Threading.Tasks;
using System;
using Microsoft.AspNetCore.Mvc.ModelBinding;

public class ViewRenderService
{
    private readonly ICompositeViewEngine _viewEngine;
    private readonly ITempDataProvider _tempDataProvider;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public ViewRenderService(ICompositeViewEngine viewEngine, ITempDataProvider tempDataProvider, IHttpContextAccessor httpContextAccessor)
    {
        _viewEngine = viewEngine;
        _tempDataProvider = tempDataProvider;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<string> RenderViewToStringAsync(Controller controller, string viewPath, object model)
    {
        var httpContext = _httpContextAccessor.HttpContext ?? throw new Exception("HttpContext is null");
        var actionContext = new ActionContext(httpContext, controller.RouteData, controller.ControllerContext.ActionDescriptor, controller.ModelState);

        using (var sw = new StringWriter())
        {
            var viewResult = _viewEngine.GetView(executingFilePath: null, viewPath: viewPath, isMainPage: true);

            if (viewResult.View == null)
            {
                viewResult = _viewEngine.FindView(actionContext, viewPath, isMainPage: true);
            }

            if (viewResult.View == null)
            {
                var locations = string.Join(Environment.NewLine, viewResult?.SearchedLocations ?? new string[] { });
                throw new FileNotFoundException($"❌ View file not found at: {viewPath}{Environment.NewLine}Searched locations:{Environment.NewLine}{locations}");
            }

            var viewDictionary = new ViewDataDictionary(new EmptyModelMetadataProvider(), controller.ModelState)
            {
                Model = model
            };

            var viewContext = new ViewContext(
                actionContext,
                viewResult.View,
                viewDictionary,
                new TempDataDictionary(httpContext, _tempDataProvider),
                sw,
                new HtmlHelperOptions()
            );

            await viewResult.View.RenderAsync(viewContext);
            return sw.ToString();
        }
    }
}
