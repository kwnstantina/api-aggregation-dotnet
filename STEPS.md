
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


4. Typed HttpClient with resilience

At this step we will fix the ISSUE we created at the step 3 with the `each provider will have the own typed HttpClient`
Goal: Apply proper error handling, handle transient failures gracefully and implement a
fallback mechanism in case any of the external APIs are unavailable.

Based on the official documentation I added:
*rate limiter*: caps concurrent outgoing calls.
*total request timeout*: The max time for the whole call, 10s
*retry*: 2 retries,200ms based delay.Retries 5xx, 408, 429,networ kerrors and
timeouts, with exponential
backoff and jitter
*Circuit breaker* : After too many failures,
fails at once for a while
instead of calling a dead
API. Current set up Opens at 50% failures
over at least 5 calls in 30
s, for 15 s


*Attempt timeout* : Upper limit for one attent, 3s

_Note_: The numbers in ProviderRegistration.cs are primarily initial compromise choices, rather than values ​​that can be proven to be ideal. There is no indication in the code that they are based on measurements.

Currect Program cs changed.




5. Aggregation Service

Wrap up: We need a service that calls the selected provider in parallel,
caches each result, falls back to the last good copy when a source fails, then
filters, sorts and limits the merged list.

Decisions:Parallelism here is I/O concurrency with Task.WhenAll. The
response takes as long as the slowest source, and a failing source degrades to cached
data instead of failing the request.
Circuit break per retry not to act per result.

I get error  ---> System.InvalidOperationException: Error while validating the service descriptor 'ServiceType: ApiAggregator.Api.Services.IAggregationService Lifetime: Scoped ImplementationType: ApiAggregator.Api.Services.AggregationService': Unable to resolve service for type 'Microsoft.Extensions.Caching.Memory.IMemoryCache' while attempting to activate 'ApiAggregator.Api.Services.AggregationService'. 

So I added also to the Program.cs all the DI missing.


6. Controller with Exceptions
7. Statistics

Goal: Create an API endpoint to retrieve request statistics. Specifically, return for each API
the total number of requests and the average response time, grouped in
performance buckets (e.g. fast &lt;100ms, average 100-200ms, slow &gt; 200ms – the
values are indicative feel free to tweak). For the purposes of the exercise source
data can be stored in memory.

I will create a DelegatingHandler in each source's HttpClient times every outgoing call and writes it to a thread-safe in-memory store. GET /api/statistics reads the store and returns, per API, the request count and average time, split into fast / average / slow buckets.

Let's define our Models, Options
Link the StatisticHanlder with the Provider HTTP pipeline.
For atomic updates and consistent snapshopts for reders I used   a ConcurrentDictionary with a lock per API for the store.


8. Goal:Implement a background service that periodically analyzes performance statistics
and logs performance anomalies (e.g. when the average performance of an external
API over the last 5 minutes is over 50% bigger than the average performance of the
API).

The detector is pure logic over the statistics store, tested with a
fake clock. The background service  runs it on a PeriodicTimer and logs structured
warnings.


9. Goal: Secure the API using JWT bearer authentication.

The demo issues its own HMAC-signed tokens to keep the project
self-contained. In production I would delegate sign-in to an identity provider and only validate tokens here. I uncomment the [Authorize] on the controllers


10. Goal: Write unit tests to ensure the reliability and correctness of the codebase.

I will use some helpers for the unit Tests.
The tests cover the behaviour that matters: failure isolation, the
fallback, caching, real parallelism and thread safety.Not integration tests on this project.