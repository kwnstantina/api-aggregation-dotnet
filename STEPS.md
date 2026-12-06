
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

I have added for states for the provider. Live, Cached, Failed, Stale

3. The external API provider as an interface

Read the documentation for each of the three APIs
I didn't add Token for Github at this stage.

Despite of the  comppiler warnings (It’s a nullable reference warning, specifically compiler warning CS8604), I did't fallback to an emty response for now, but I decided to throw exception instead.

- Contract: a provider only fetches and maps; it never catches errors.
  - API error (4xx/5xx): GetFromJsonAsync calls EnsureSuccessStatusCode and throws HttpRequestException.
  - Empty body (null): the provider throws explicitly an empty body.
    First I returned an empty list, but then the aggregator would report "Live, 0 items" and
    never use the fallback. Then I let it fail with a NullReferenceException – it worked, but
    the compiler warned and the log looked like a bug. An explicit exception states the intent.
  - No results (unknown city): empty list. This is a valid answer, not a failure.
  The exception is the signal for the aggregator to fall back to the last good data.

For now each provider will have the own typed HttpClient with each one name.






