// IAICertification, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// IAICertification.ActionFilters.AuthorizeUser
using System.Web.Mvc;
using System.Web.Routing;
using System.Linq;
using System.Configuration;
using System.Web;
using IAICertification.Constants;
using IAICertification.Helpers;
using IAICertification.Models;
using IAICertification.Repositories;
namespace IAICertification.ActionFilters
{
	public class AuthorizeUser : ActionFilterAttribute
	{
		private string Action;

		public string Type
		{
			get
			{
				return Action;
			}
			set
			{
				Action = value;
			}
		}

		public override void OnActionExecuting(ActionExecutingContext filterContext)
		{
			string httpMethod = filterContext.HttpContext.Request.HttpMethod.ToLower();
			string controllerName = filterContext.RouteData.Values["controller"] as string;
			bool isExamRoute = string.Equals(controllerName, "Exam", System.StringComparison.OrdinalIgnoreCase);
			bool isAuthenticate = false;
			string[] role = Action.Split('|');
			string[] array = role;
			foreach (string item in array)
			{
				if (item.Equals("Admin"))
				{
					isAuthenticate = isAuthenticate || filterContext.HttpContext.Session[Key.ADMIN] != null;
				}
				else if (item.Equals("Tutor"))
				{
					isAuthenticate = isAuthenticate || (filterContext.HttpContext.Session[Key.TUTOR] != null && filterContext.HttpContext.Session[Key.LOGIN_TYPE].ToString() == item);
				}
				else if (item.Equals("Reviewer"))
				{
					isAuthenticate = isAuthenticate || (filterContext.HttpContext.Session[Key.REVIEWER] != null && filterContext.HttpContext.Session[Key.LOGIN_TYPE].ToString() == item);
				}
				else if (item.Equals("Member"))
				{
					isAuthenticate = isAuthenticate || (filterContext.HttpContext.Session[Key.MEMBER] != null && filterContext.HttpContext.Session[Key.LOGIN_TYPE].ToString() == item);
				}
			}
			if (!isAuthenticate)
			{
				if (httpMethod == "get")
				{
					if (role[0] == Key.ADMIN)
					{
						filterContext.Result = new RedirectToRouteResult(new RouteValueDictionary(new
						{
							controller = "Auth",
							action = "Admin"
						}));
					}
					else if (role[0] == Key.TUTOR)
					{
						filterContext.Result = new RedirectToRouteResult(new RouteValueDictionary(new
						{
							controller = "Auth",
							action = "Tutor"
						}));
					}
					else if (role[0] == Key.REVIEWER)
					{
						filterContext.Result = new RedirectToRouteResult(new RouteValueDictionary(new
						{
							controller = "Auth",
							action = "Reviewer"
						}));
					}
					else
					{
						filterContext.Result = new RedirectToRouteResult(new RouteValueDictionary(new
						{
							controller = "Auth",
							action = "Member"
						}));
					}
				}
				else if (httpMethod == "post")
				{
					JSONHelper helper = JSONHelper.GetInstance();
					JavaScriptResult response2 = new JavaScriptResult();
					string url2 = "";
					url2 = ((role[0] == Key.ADMIN) ? "/Auth/Admin" : ((role[0] == Key.TUTOR) ? "/Auth/Tutor" : ((!(role[0] == Key.REVIEWER)) ? "/Auth/Member" : "/Auth/Reviewer")));
					string applicationUrl = ConfigurationManager.AppSettings["ApplicationUrl"] ?? filterContext.HttpContext.Request.Url.GetLeftPart(System.UriPartial.Authority);
					string redirectUrl = applicationUrl.TrimEnd('/') + url2;
					response2.Script = "window.location.href = \"" + HttpUtility.JavaScriptStringEncode(redirectUrl) + "\"";
					response2.ExecuteResult(filterContext);
				}
			}
			else if (httpMethod == "get")
			{
				if (filterContext.HttpContext.Session[Key.LOGIN_TYPE] != null && filterContext.HttpContext.Session[Key.LOGIN_TYPE].ToString() == Key.MEMBER && filterContext.HttpContext.Session["IN EXAM"] != null && !isExamRoute)
				{
					filterContext.Result = new RedirectToRouteResult(new RouteValueDictionary(new
					{
						controller = "Exam",
						action = "Intro"
					}));
				}
			}
			else if (httpMethod == "post" && filterContext.HttpContext.Session[Key.LOGIN_TYPE] != null && filterContext.HttpContext.Session[Key.LOGIN_TYPE].ToString() == Key.MEMBER && filterContext.HttpContext.Session["IN EXAM"] != null && !isExamRoute)
			{
				JavaScriptResult response = new JavaScriptResult();
				string url = "/Exam/Intro";
				string applicationUrl = ConfigurationManager.AppSettings["ApplicationUrl"] ?? filterContext.HttpContext.Request.Url.GetLeftPart(System.UriPartial.Authority);
				string redirectUrl = applicationUrl.TrimEnd('/') + url;
				response.Script = "window.location.href = \"" + HttpUtility.JavaScriptStringEncode(redirectUrl) + "\"";
				response.ExecuteResult(filterContext);
			}
			string actionName = filterContext.RouteData.Values["action"] as string;
			bool isSebPage = string.Equals(actionName, "SebRequired", System.StringComparison.OrdinalIgnoreCase) ||
				string.Equals(actionName, "ConfirmSeb", System.StringComparison.OrdinalIgnoreCase) ||
				string.Equals(actionName, "ExitExam", System.StringComparison.OrdinalIgnoreCase) ||
				string.Equals(actionName, "ExitTransferDevice", System.StringComparison.OrdinalIgnoreCase) ||
				string.Equals(actionName, "GetDoubleLoginWarning", System.StringComparison.OrdinalIgnoreCase) ||
				string.Equals(actionName, "GetDeviceTransferStatus", System.StringComparison.OrdinalIgnoreCase);
			bool isDoubleLoginHeartbeat = string.Equals(actionName, "GetDoubleLoginWarning", System.StringComparison.OrdinalIgnoreCase);
			bool isTransferLifecycleAction = string.Equals(actionName, "GetDeviceTransferStatus", System.StringComparison.OrdinalIgnoreCase) ||
				string.Equals(actionName, "ExitTransferDevice", System.StringComparison.OrdinalIgnoreCase);
			if (Action.Split('|').Contains("Member") && filterContext.HttpContext.Session[Key.MEMBER] is Member member &&
				filterContext.HttpContext.Session["IN EXAM"] != null && !isDoubleLoginHeartbeat && !isTransferLifecycleAction)
			{
				LoginExam activeLogin = LoginExamRepository.GetInstance().GetActive(member.Id);
				bool isIntro = filterContext.HttpContext.Request.Url.AbsolutePath.TrimEnd('/').EndsWith("/Exam/Intro", System.StringComparison.OrdinalIgnoreCase);
				bool transferPending = LoginExamRepository.IsTransferPending(activeLogin);
				bool isPreviousDeviceAfterApprovedTransfer = activeLogin != null && LoginExamRepository.IsTransferApproved(activeLogin) &&
					string.Equals(activeLogin.TransferSessionToken, filterContext.HttpContext.Session.SessionID, System.StringComparison.Ordinal);
				bool sessionIsCurrent = activeLogin != null && !transferPending &&
					LoginExamRepository.GetSessionToken(activeLogin.Token) == filterContext.HttpContext.Session.SessionID;
				if (activeLogin != null && !sessionIsCurrent && !transferPending && !isPreviousDeviceAfterApprovedTransfer &&
					!string.Equals(filterContext.HttpContext.Session["DOUBLE_LOGIN_DETECTED_FOR"] as string, member.Id, System.StringComparison.Ordinal))
				{
					if (DeviceTransferHistoryRepository.GetInstance().RecordDetection(activeLogin.Id, member.Id, System.DateTime.Now) == 1)
						filterContext.HttpContext.Session["DOUBLE_LOGIN_DETECTED_FOR"] = member.Id;
				}
				bool isTransferEntry = string.Equals(actionName, "RequestDeviceTransfer", System.StringComparison.OrdinalIgnoreCase) ||
					isSebPage;
				if (isIntro || isTransferEntry)
				{
					// Keep transfer and SEB recovery routes reachable. Intro shows the active-device state;
					// exam pages below remain restricted to the session token stored in LoginExam.
				}
				else if (transferPending)
				{
					filterContext.Result = new RedirectToRouteResult(new RouteValueDictionary(new { controller = "Exam", action = "Intro" }));
				}
				else if (!sessionIsCurrent)
				{
					DeviceTransferHistoryRepository.GetInstance().ResolveOpenForMember(member.Id, System.DateTime.Now);
					filterContext.HttpContext.Session[Key.MEMBER] = null;
					filterContext.HttpContext.Session[Key.LOGIN_TYPE] = null;
					filterContext.HttpContext.Session[Key.USER_NAME] = null;
					filterContext.HttpContext.Session[Key.USER_PHOTO] = null;
					filterContext.HttpContext.Session["IN EXAM"] = null;
					filterContext.HttpContext.Session[Key.EXAM_REGISTRATION_DETAIL_ID] = null;
					filterContext.Result = new RedirectToRouteResult(new RouteValueDictionary(new { controller = "Auth", action = "Member" }));
				}
			}
			if (Action.Split('|').Contains("Member") && filterContext.HttpContext.Session[Key.MEMBER] is Member && isExamRoute)
			{
				bool userAgentHasSeb = (filterContext.HttpContext.Request.UserAgent ?? string.Empty)
					.IndexOf("SEB", System.StringComparison.OrdinalIgnoreCase) >= 0;
				if (userAgentHasSeb)
					filterContext.HttpContext.Session["SEB_DETECTED"] = true;
				if (!isSebPage && !userAgentHasSeb && filterContext.HttpContext.Session["SEB_API_VERIFIED"] as bool? != true)
					filterContext.Result = new RedirectToRouteResult(new RouteValueDictionary(new { controller = "Exam", action = "SebRequired" }));
			}
			base.OnActionExecuting(filterContext);
		}
	}
}
