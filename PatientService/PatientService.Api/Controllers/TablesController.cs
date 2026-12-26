using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace PatientService.Api.Controllers;

[Authorize]
[Route("api/tables")]
public sealed class TablesController : ApiControllerBase
{
    public sealed record Column(string Key, string Title, string Field, string Type = "text",
        bool Sortable = true, bool Filterable = true, bool Visible = true);

    private static Column Display(string key, string title) => new(key, title, key, "display", false, false);
    private static readonly Column Patient = new("patient", "مشخصات بیمار","patientName");
    private static readonly Column Open = Display("open", "جزئیات");
    private static readonly Column Actions = Display("actions", "عملیات");
    private static readonly Column Status = new("status", "وضعیت", "status", "workflow");
    private static readonly Column Date = new("date", "تاریخ درخواست", "requestedAt", "timestamp");
    private static readonly Column Reason = new("reason", "علت", "reason");
    private static readonly Column Department = new("department", "بخش","departmentName");

    // Array order is the default display order. Render-only columns have no query selector.
    private static readonly Dictionary<string, Column[]> Tables = new()
    {
        ["patients"] = [new("name","نام بیمار","name"), new("nationalCode","کد ملی","nationalCode"),
            new("birthDate","تاریخ تولد","birthDate","date"), new("gender","جنسیت","gender","gender"),
            new("createdAt","تاریخ ثبت","createdAt","timestamp"), Display("progress","وضعیت پذیرش"), Display("actions","اقدام بعدی")],
        ["employees"] = [new("name","نام و نام خانوادگی","name"), new("email","ایمیل","email"),
            Display("roles","نقش‌ها"), new("status","وضعیت","status","active"), new("createdAt","تاریخ ایجاد","createdAt","timestamp"), Actions],
        ["menu"] = [new("title","عنوان","title"), new("path","صفحهٔ مقصد","path"), new("order","ترتیب","sortOrder","number"),
            new("roles","نقش‌ها","roles"), new("visible","نمایش","isVisible","boolean"), Actions],
        ["departments"] = [new("name","نام بخش","name"), new("code","کد بخش","code")],
        ["records"] = [new("date","تاریخ","createdAt","timestamp"),new("reason","علت مراجعه","reason"),Display("details","جزئیات")],
        ["history"] = [new("date","تاریخ","performedAt","timestamp"),new("step","مرحله","step"),new("status","وضعیت جدید","toStatus")],
        ["admissions"] = [Patient,new("date","تاریخ پذیرش","admissionDate","timestamp"),Department,
            new("status","وضعیت","status","admission"),Open],
        ["transfers"] = [Patient,Date,Status,new("department","مبدأ / مقصد","departmentName"),new("route","از بخش / به بخش","departmentName"),Reason,Open,Actions],
        ["discharges"] = [Patient,Date,Status,Department,Reason,Open,Actions]
    };

    [HttpGet]
    public IReadOnlyDictionary<string, Column[]> Get() => Tables;
}
