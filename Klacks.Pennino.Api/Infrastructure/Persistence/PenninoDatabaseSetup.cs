// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Microsoft.EntityFrameworkCore;

namespace Klacks.Pennino.Api.Infrastructure.Persistence;

/// <summary>
/// Registers the database context of Pennino (PostgreSQL, snake case names) with the connection string <c>ConnectionStrings:Default</c>,
/// after <see cref="PenninoDatabaseName.Require"/> has accepted its database name.
/// </summary>
public static class PenninoDatabaseSetup
{
    public const string ConnectionStringName = "Default";

    /// <param name="services">The service collection that receives the context</param>
    /// <param name="configuration">Application configuration; supplies the connection string</param>
    public static IServiceCollection AddPenninoDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = PenninoDatabaseName.Require(configuration.GetConnectionString(ConnectionStringName));
        return services.AddDbContext<PenninoDbContext>(options => options
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention());
    }
}
