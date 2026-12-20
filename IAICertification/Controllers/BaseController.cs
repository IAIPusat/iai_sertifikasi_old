// IAICertification, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// IAICertification.Controllers.BaseController
using System;
using System.Diagnostics;
using System.Linq;
using System.Web.Mvc;
using IAICertification.Helpers;
using IAICertification.Models;
using IAICertification.Repositories;

public class BaseController : Controller
{
	private ActivityLogRepository activityLogRepository;

	protected JSONHelper jsonHelper;

	public BaseController()
	{
		jsonHelper = JSONHelper.GetInstance();
	}

	public virtual string JsonSerialize(object data)
	{
		return jsonHelper.Serialize(data);
	}

	public virtual ActionResult ResponseJson(string status, string message)
	{
		return Content(JsonSerialize(new { status, message }), "application/json");
	}

	public virtual ActionResult ResponseJson(string status, string message, string url)
	{
		return Content(JsonSerialize(new
		{
			status = status,
			message = new { message, url }
		}), "application/json");
	}

	public ActionResult SaveLog(Exception e)
	{
		StackTrace st = new StackTrace(e, fNeedFileInfo: true);
		ActivityLog log = new ActivityLog
		{
			ApplicationId = 0,
			UserId = "",
			Description = jsonHelper.Serialize(new
			{
				Category = "Error",
				Message = GetMessage(st),
				Timestamp = DateTime.Now.ToString()
			})
		};
		activityLogRepository.Add(log);
		return ResponseJson("Error (543)", "Error Occured. Please contact your system administrator.");
	}

	public string GetMessage(StackTrace st)
	{
		string message = "";
		foreach (StackFrame item in st.GetFrames().Take(15).ToList())
		{
			message = string.Concat(message, "(", item.GetFileName(), ", ", item.GetMethod(), ", ", item.GetFileLineNumber(), ")");
			if (!item.Equals(st.GetFrames().Last()))
			{
				message += ", ";
			}
		}
		return message;
	}
}
