using System.Web;
using System.Web.Mvc;

namespace LTWeb_Nhom_2_QLBanVePTDL
{
    public class FilterConfig
    {
        public static void RegisterGlobalFilters(GlobalFilterCollection filters)
        {
            filters.Add(new HandleErrorAttribute());
        }
    }
}
