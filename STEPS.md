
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


2. Define our models


`2.1` I started with the object structure of the aggregated item.
The data that we need such as Provider ,Url, Date, Relevance.
For now the Date is oen field ideally I would create concrete use of this field to describe when it is, generated, published or observed.
What fields are required or optional?

`2.2` Validation and filters for our API
Goal: Provide the option to filter and sort the aggregated data based on specified
parameters (e.g., date, relevance, category).

 I used for simplicity the Data Annotations.
 Something that I did is that i used specifically the Location as filter for the weather. It is not applied to a general query aggregation but for simplicity I will add keep it like that for now. 

`2.3` Response

Goal: Apply proper error handling, handle transient failures gracefully and implement a
fallback mechanism in case any of the external APIs are unavailable.

I have added for states for the provider. Live




