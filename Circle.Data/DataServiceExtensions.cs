using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Circle.Data;

public static class DataServiceExtensions
{
    public static IServiceCollection AddCircleData(
        this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<CircleDbContext>(o =>
            o.UseSqlServer(connectionString,
                sql => sql.MigrationsAssembly("Circle.Data")));
        services.AddScoped<Services.IProfileService, Services.ProfileService>();
        services.AddScoped<Services.IPostService, Services.PostService>();
        services.AddScoped<Services.IReactionService, Services.ReactionService>();
        services.AddScoped<Services.ICommentService, Services.CommentService>();
        services.AddScoped<Services.IFollowService, Services.FollowService>();
        return services;
    }
}