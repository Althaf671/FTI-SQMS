using System.ComponentModel.DataAnnotations;
using System.Reflection;
using FTI.SQMS.Web.Attributes;

namespace FTI.SQMS.Web.Extensions;

internal static class DisplayNameExtensions
{
    public static string GetDisplayName(
        this PropertyInfo property,
        bool isAdmin)
    {
        if (isAdmin && property.IsDefined(typeof(ExcludeDisplayNameFromPublicAttribute), true))
        {
            return property.Name;
        }

        return property.GetCustomAttribute<DisplayAttribute>()?.GetName()
            ?? property.Name;
    }
}