using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace RMBooks.Filters
{
    public class CustomerOnlyAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            var http = context.HttpContext;
            var custId = http.Session.GetInt32("cust_id");
            if (custId == null)
            {
                context.Result = new RedirectToActionResult("Login", "Customer", null);
            }
        }
    }
}
