# Oasis

A small, runnable demonstration of extracting a microservice from a legacy application
without changing how that application behaves.

The legacy app keeps todo lists. The service being extracted is **identity**: who the
users are. The two talk through one port, `IServiceCommunicator<TTenant>`, and the
`OVER_THE_WIRE` flag decides which implementation is wired in:

| `OVER_THE_WIRE` | Identity runs              | Communicator                   |
| --------------- | -------------------------- | ------------------------------ |
| unset / `false` | inside the legacy process  | `InProcessServiceCommunicator` |
| `true`          | as `apps/identity-service` | `HttpServiceCommunicator`      |

Nothing else differs. The approval tests prove it: every scenario runs under both
settings and is compared against the _same_ approved file.

## Running it

```sh
pnpm install
npx nx db legacy                   # SQL Server in Docker, on port 1434
```

Before extraction — one process:

```sh
npx nx serve legacy                # :5180
```

After extraction — two processes, same behaviour:

```sh
npx nx serve identity-service      # :5190
OVER_THE_WIRE=true npx nx serve legacy
```

Either way:

```sh
TENANT=$(uuidgen)

curl -s localhost:5180/create-user \
  -H "Content-Type: application/json" -H "X-Tenant-Id: $TENANT" \
  -d '{"name":"Bob"}'
# {"id":"<userId>","name":"Bob"}

curl -s localhost:5180/create-todo-list \
  -H "Content-Type: application/json" -H "X-Tenant-Id: $TENANT" \
  -d '{"userId":"<userId>","tasks":["buy beans","grind beans"]}'
# {"id":"<listId>"}

curl -s localhost:5180/get-todo-list/<listId> -H "X-Tenant-Id: $TENANT"
# {"userName":"Bob","tasks":["buy beans","grind beans"]}
```

## The legacy app's API

Every endpoint takes an `X-Tenant-Id` header.

| Endpoint                  | Takes                                   | Returns                                     |
| ------------------------- | --------------------------------------- | ------------------------------------------- |
| `POST /create-user`       | `{ "name": string }`                    | `{ "id": uuid, "name": string }`            |
| `GET /get-user/{id}`      | a uuid                                  | `{ "id": uuid, "name": string }`            |
| `POST /create-todo-list`  | `{ "userId": uuid, "tasks": string[] }` | `{ "id": uuid }`                            |
| `GET /get-todo-list/{id}` | a uuid                                  | `{ "userName": string, "tasks": string[] }` |

This is the legacy app's own contract. It is deliberately _not_ the `POST /{RequestName}`
protocol that services speak to each other — that one is an internal detail of the seam,
and the published contract must not move when the seam does.

## Tests

```sh
npx nx run-many -t test --exclude legacy-approval-tests   # unit tests
npx nx test legacy-approval-tests                         # approvals, both modes
```

The approval tests start the real applications on ephemeral ports and drive them over
real HTTP. Each scenario runs twice — identity in process, then identity behind its own
listener — and both runs are approved against one file in
`apps/legacy-approval-tests/Approvals/`. A scenario that only passes one way fails.

To approve a change, run the tests, read the `.received.txt` file next to the
`.approved.txt` one, and if it is right, rename it over the top.

## How the pieces fit

| Project                                | Role                                                  |
| -------------------------------------- | ----------------------------------------------------- |
| `libs/application-agnostic/server`     | The port, both adapters, the dispatcher, `MapCommand` |
| `libs/application-agnostic/repository` | Repository, unit of work, in-memory and EF stores     |
| `libs/identity-contracts`              | The messages that cross the seam — and nothing else   |
| `libs/identity`                        | The service: `User`, its handlers, its own schema     |
| `libs/todo`                            | The legacy domain: `TodoList` and its handlers        |
| `apps/legacy`                          | The legacy application                                |
| `apps/identity-service`                | The identity service once it has its own host         |
| `apps/legacy-approval-tests`           | The proof that the two are indistinguishable          |

`libs/todo` references `libs/identity-contracts` but never `libs/identity`: the legacy
domain knows the messages, not the implementation that answers them.

The in-process service gets a **container of its own** rather than sharing the legacy
app's — see `apps/legacy/Infrastructure/InProcessIdentityService.cs`. Both services want
a `UnitOfWork<Guid>`, and in a shared container whichever registered last would win,
producing failures that could not happen once the service runs elsewhere. Keeping the
containers apart means the communicator is the only thing joining the two sides, which
is already the situation after extraction.

## Finishing the extraction

Three deletions, all in `apps/legacy`:

1. the two lines in `CompositionRoot.AddIdentityAccess` that build the in-process service,
2. `Infrastructure/InProcessIdentityService.cs`,
3. the `Identity.csproj` `ProjectReference` in `Legacy.csproj`.

Nothing else in the legacy app mentions `Oasis.Identity`. The approval tests' in-process
class goes at the same time; the over-the-wire one keeps passing against the files it
already shares.

## Database migrations

```sh
npx nx add-migration legacy --args="--name=AddThing"            # todo schema
npx nx add-migration identity-service --args="--name=AddThing"  # identity schema
```

Two databases, `OasisTodo` and `OasisIdentity`, on one SQL Server container. Separate
`DbContext`s are what make the extraction possible at all; separate databases make it
literal. Both are migrated at startup by whichever host owns them.
