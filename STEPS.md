
1. Create solution and install the packages 

- Microsoft.Extensions.Http.Resilience
    why? To meet the `handle transient failures gracefully and implement a
fallback mechanism in case any of the external APIs are unavailable.`

- Microsoft.AspNetCore.Authentication.JwtBearer
 why? To secure the API using JWT bearer authentication.
- Scalar.AspNetCore
why? Document the API aggregation service, including its endpoints, input/output
formats, and any necessary setup or configuration instructions.
- Microsoft.AspNetCore.OpenApi
- Microsoft.Extensions.TimeProvider.Testing
why? To write unit tests to ensure the reliability and correctness of the codebase.
