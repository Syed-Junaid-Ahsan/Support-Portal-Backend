using Microsoft.EntityFrameworkCore;
using TeknolojeSP.Models;
using TeknolojeSP.Services;

namespace TeknolojeSP.Helpers
{
    public static class AccessControlHelper
    {
        public static IQueryable<T> Restrict<T>
            (
            this IQueryable<T> query, 
            IUserContextService userContextService
            )
            where T : class
        {
            var role = userContextService.GetUserRole();
            //var companyId = userContextService.GetCompanyId();
            //var cityId = userContextService.GetCityId();
            //var areaId = userContextService.GetAreaId();

            if (role == "SystemAdmin")
            {
                return query; 
            }

            var entityType = typeof(T);

            //if (entityType.GetProperty("CompanyId") != null)
            //{
            //    query = query.Where(e => EF.Property<int>(e, "CompanyId") == companyId);
            //}

            //if (role == "CityHead" && entityType.GetProperty("CityId") != null)
            //{
            //    query = query.Where(e => EF.Property<int>(e, "CityId") == cityId);
            //}

            //if ((role == "AreaHead" || role == "Rider") && entityType.GetProperty("AreaId") != null)
            //{
            //    query = query.Where(e => EF.Property<int>(e, "AreaId") == areaId);
            //}

            return query;
        }
    }
}
