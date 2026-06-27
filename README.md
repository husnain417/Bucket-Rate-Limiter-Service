# Rate Limiter Service

A high-performance C# distributed rate limiting service that supports Token Bucket and Sliding Window Log algorithms backed by Redis.

## What This Service Does

This service provides an API for checking rate limits dynamically on a client-by-client basis. It offers two limit evaluation modes:
1. **Token Bucket**: Allows steady-state request processing combined with dynamic bucket refills and bursts (atomic via Lua scripts in Redis).
2. **Sliding Window Log**: Evaluates a exact rolling time window of requests (atomic via transactions using Sorted Sets in Redis) to restrict requests precisely within a moving window.

It features administrative endpoints to modify client configurations dynamically without restarting services.

---

## Architecture

The project follows a clean architectural layout:

```
 RateLimiterService (Solution)
 ├── RateLimiter.Core           <- Pure domain models, interfaces, & algorithms
 ├── RateLimiter.Infrastructure  <- Redis connection, data models, & store logic
 ├── RateLimiter.Api            <- ASP.NET Core controllers, API routing, & HTTP headers
 └── RateLimiter.Tests          <- Unit & integration testing suite (xUnit)
```

### 1. `RateLimiter.Core`
- Contains core abstractions (`IRateLimiterStore`), models (`ClientConfig`, `RateLimitResult`), and pure implementations (`TokenBucket`).
- Designed to have zero external dependencies so that the core domain logic remains highly testable, independent of Redis or HTTP contexts.

### 2. `RateLimiter.Infrastructure`
- Concrete implementations of the store interface (like `RedisRateLimiterStore`) interacting directly with Redis.
- Implements Lua scripts for token bucket atomicity and transactions for sliding window logs.

### 3. `RateLimiter.Api`
- Exposes API endpoints under `/admin` and `/ratelimit`.
- Connects HTTP request flows to the core store logic and sets standard rate limiting response headers (`X-RateLimit-Limit`, `X-RateLimit-Remaining`, and `X-RateLimit-Reset`).

### 4. `RateLimiter.Tests`
- Comprehensive xUnit suite verifying token bucket math, client config round-trips, concurrent request safety, and sliding window boundaries.

---

## Running Locally

### Prerequisites
- Docker (for Redis)
- .NET 10.0 SDK

### 1. Start Redis
Launch a local Redis container mapped to port `6380` (used in API and Tests configuration):
```bash
docker run -d --name redis-rl -p 6380:6379 redis:7
```

### 2. Run the API Service
Navigate to the API folder and start the server:
```bash
dotnet run --project RateLimiter.Api/RateLimiter.Api.csproj
```
The server will start listening at `http://localhost:5281` (or local port specified in launch settings).

---

## Example API Commands

### 1. Update/Configure Client Rate Limits
Create or update a client's configuration:
- Mode `0` = Token Bucket
- Mode `1` = Sliding Window

```bash
curl -X PUT http://localhost:5281/admin/clients/client-abc/config \
  -H "Content-Type: application/json" \
  -d '{"requestsPerSecond": 5, "burstSize": 10, "mode": 0}'
```

### 2. Verify Rate Limit Check
Check if a client is allowed to perform a request right now:
```bash
curl -X POST http://localhost:5281/ratelimit/check \
  -H "Content-Type: application/json" \
  -d '{"clientKey": "client-abc"}'
```

Response:
```json
{
  "allowed": true,
  "limit": 10,
  "remaining": 9,
  "resetUnixSeconds": 1782563689
}
```

---

## Redis Lua Script Atomicity

In distributed environments, standard read-then-write rate limit operations are prone to race conditions (e.g. multiple clients reading the same token count and writing back incorrect states). 

To solve this, the Token Bucket implementation evaluates rate checks atomically within Redis using a Lua script (`EVAL`).

```lua
local key = KEYS[1]
local data = redis.call('GET', key)
-- ... [refill calculations] ...
-- ... [consumption check] ...
redis.call('SET', key, cjson.encode({...}))
return {allowed, tostring(tokens), tostring(lastRefill)}
```

### Why This Works
1. **Single-Threaded Execution**: Redis runs Lua scripts single-threaded in a blocking fashion. No other client command or script can interleave mid-execution.
2. **Reduced Network Roundtrips**: Reading state, updating timestamp, refilling tokens, consuming a token, and persisting the final state back to Redis are done inside a single network command.
