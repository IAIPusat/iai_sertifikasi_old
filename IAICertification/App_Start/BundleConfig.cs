using System.Web;
using System.Web.Optimization;

namespace IAICertification
{
    public class BundleConfig
    {
        // For more information on bundling, visit https://go.microsoft.com/fwlink/?LinkId=301862
        public static void RegisterBundles(BundleCollection bundles)
        {
            bundles.Add(new StyleBundle("~/BackEnd/Content/css").Include(
                      "~/Content/Vendors/bootstrap-3.3.6/css/bootstrap.min.css",
                      "~/Content/Vendors/jasny-bootstrap-3.1.3/css/jasny-bootstrap.min.css",
                      "~/Content/Vendors/sweetalert/sweetalert.css",
                      "~/Content/Vendors/growl/jquery.growl.css",
                      "~/Content/Vendors/datatable/datatables.min.css",
                      "~/Content/Vendors/font-awesome-4.5.0/css/font-awesome.min.css",
                      "~/Content/Vendors/list/flat/red.css",
                      "~/Content/Vendors/list/flat/grey.css",
                      "~/Content/Vendors/bootstrap-select/css/bootstrap-select.css",
                      "~/Content/Styles/backend.css",
                      "~/Content/Vendors/datepicker/css/datepicker.css"));

            bundles.Add(new StyleBundle("~/FrontEnd/Content/css").Include(
                      "~/Content/Vendors/bootstrap-3.3.6/css/bootstrap.min.css",
                      "~/Content/Vendors/sweetalert/sweetalert.css",
                      "~/Content/Vendors/font-awesome-4.5.0/css/font-awesome.min.css",
                      "~/Content/Styles/frontend.css",
                      "~/Content/Styles/animate.css",
                      "~/Content/Vendors/growl/jquery.growl.css"));

            bundles.Add(new StyleBundle("~/Content/homestyle").Include(
                      "~/Content/Vendors/bootstrap-3.3.6/css/bootstrap.min.css",
                      "~/Content/Vendors/sweetalert/sweetalert.css",
                      "~/Content/Vendors/font-awesome-4.5.0/css/font-awesome.min.css",
                      "~/Content/Styles/vecode.css",
                      "~/Content/Styles/animate.css",
                      "~/Content/Vendors/growl/jquery.growl.css"));

            bundles.Add(new StyleBundle("~/BackEnd/Content/login").Include(
                      "~/Content/Styles/backend-login.css"));

            bundles.Add(new StyleBundle("~/FrontEnd/Content/login").Include(
                      "~/Content/Styles/frontend-login.css"));

            bundles.Add(new ScriptBundle("~/bundles/jquery").Include(
                        "~/Content/Vendors/jquery-2.2.4.js"));

            bundles.Add(new ScriptBundle("~/bundles/sweetalert").Include(
                       "~/Content/Vendors/sweetalert/sweetalert.min.js",
                       "~/Content/Vendors/growl/jquery.growl.js"));

            bundles.Add(new ScriptBundle("~/bundles/growljs").Include(
                       "~/Content/Vendors/growl/jquery.growl.js"));

            // Use the development version of Modernizr to develop with and learn from. Then, when you're
            // ready for production, use the build tool at http://modernizr.com to pick only the tests you need.
            bundles.Add(new ScriptBundle("~/bundles/modernizr").Include(
                        "~/Content/Vendors/modernizr-2.6.2/modernizr-2.6.2.js"));

            bundles.Add(new ScriptBundle("~/bundles/bootstrap").Include(
                      "~/Content/Vendors/bootstrap-3.3.6/js/bootstrap.min.js",
                      "~/Content/Vendors/jasny-bootstrap-3.1.3/js/jasny-bootstrap.min.js",
                      "~/Content/Vendors/datepicker/js/bootstrap-datepicker.js",
                      "~/Content/Vendors/bootstrap-select/js/bootstrap-select.js",
                      "~/Scripts/moment.js",
                      "~/Scripts/bootstrap-datetimepicker.js",
                      "~/Content/Vendors/datepicker/js/bootstrap-datepicker.js"));

            bundles.Add(new ScriptBundle("~/BackEnd/bundles/afterscript").Include(
                      "~/Content/Scripts/customJavaScript.js",
                      "~/Content/Vendors/list/icheck.min.js"));

            bundles.Add(new ScriptBundle("~/bundles/afterscriptDataTable").Include(
                      "~/Content/Vendors/datatable/datatables.js"));

            bundles.Add(new ScriptBundle("~/bundles/ajax").Include(
                      "~/Scripts/jquery-1.10.2.js",
                      "~/Scripts/jquery.unobtrusive-ajax.js"));

            bundles.Add(new ScriptBundle("~/backend/bundles/cekAdminPriveleges").Include(
                "~/Scripts/CekAdminPriveleges.js"));
        }
    }
}
