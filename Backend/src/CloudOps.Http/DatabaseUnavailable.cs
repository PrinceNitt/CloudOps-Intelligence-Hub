using System.Data.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace CloudOps.Http;

/// <summary>
/// Detects database-unavailability conditions and maps them to
/// 503 Service Unavailable RFC 7807 ProblemDetails.
///
/// Connectivity, timeout, login, and missing connection-string failures are
/// treated as unavailability so clients can retry. Constraint, conversion,
/// and other data errors are not treated as outages.
/// </summary>
public static class DatabaseUnavailable
{
    private const string NotInitializedMessage =
        "The ConnectionString property has not been initialized.";

    // SQL Server errors that mean the database rejected the statement or data,
    // not that the server is unreachable.
    private static readonly HashSet<int> DataOrConstraintErrorNumbers =
    [
        245,  // conversion failed
        515,  // cannot insert NULL
        544,  // identity insert
        547,  // FK / CHECK constraint
        2601, // unique index
        2627, // unique constraint
        2628, // string truncation
        8114, // data type conversion
        8115, // arithmetic overflow
        8152  // string truncation
    ];

    // SQL Server errors that mean the server cannot be reached or used.
    private static readonly HashSet<int> ConnectivityOrTimeoutErrorNumbers =
    [
        -2,    // timeout
        -1,    // connection broken
        2,     // server not found / timeout
        53,    // network path not found
        64,    // connection forcibly closed
        233,   // connection initialization
        4060,  // cannot open database
        10053, // connection aborted
        10054, // connection reset
        10060, // connection timed out
        10061, // connection refused
        11001, // host not found
        18456, // login failed
        40197, // Azure SQL processing error
        40501, // Azure SQL busy
        40613, // Azure SQL unavailable
        49918, // Azure SQL not enough resources
        49919, // Azure SQL too many create/update
        49920  // Azure SQL too many requests
    ];

    /// <summary>
    /// Returns true when <paramref name="exception"/> (or any inner exception) is a
    /// connectivity, timeout, login, or missing connection-string failure.
    /// Constraint and data errors return false.
    /// </summary>
    public static bool Is(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is InvalidOperationException invalidOperation
                && invalidOperation.Message.Contains(NotInitializedMessage, StringComparison.Ordinal))
            {
                return true;
            }

            if (current is TimeoutException)
            {
                return true;
            }

            if (current is SqlException sqlException)
            {
                if (IsDataOrConstraintError(sqlException))
                {
                    return false;
                }

                if (IsConnectivityOrTimeoutError(sqlException))
                {
                    return true;
                }

                return false;
            }

            // A non-SQL DbException is not treated as an outage by itself.
            // Classification continues through inner exceptions.
            if (current is DbException)
            {
                continue;
            }
        }

        return false;
    }

    /// <summary>Builds the 503 ProblemDetails response for database unavailability.</summary>
    public static IResult Result()
    {
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status503ServiceUnavailable,
            Title = "Service unavailable",
            Detail = "The database is unavailable. Please retry the request shortly.",
            Type = "https://api.cloudops.example/problems/database-unavailable",
        };
        problem.Extensions["code"] = "Database.Unavailable";
        return Results.Problem(problem);
    }

    private static bool IsDataOrConstraintError(SqlException exception)
    {
        if (DataOrConstraintErrorNumbers.Contains(exception.Number))
        {
            return true;
        }

        foreach (SqlError error in exception.Errors)
        {
            if (DataOrConstraintErrorNumbers.Contains(error.Number))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsConnectivityOrTimeoutError(SqlException exception)
    {
        if (exception.IsTransient
            || ConnectivityOrTimeoutErrorNumbers.Contains(exception.Number))
        {
            return true;
        }

        foreach (SqlError error in exception.Errors)
        {
            if (ConnectivityOrTimeoutErrorNumbers.Contains(error.Number))
            {
                return true;
            }
        }

        return false;
    }
}
