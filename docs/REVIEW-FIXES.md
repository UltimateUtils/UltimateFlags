# 코드 리뷰 수정 내역

- 근거: [`docs/REVIEW.md`](REVIEW.md)의 리뷰 결과 1~11번 (리뷰 커밋 `6c902a7`)
- 브랜치: `wip`, 커밋 11개 (`9a4482a` ~ `bb28597`), 아직 push하지 않음
- 기준일: 2026-12-10
- 테스트: `dotnet test UltimateFlags.slnx` 기준 **1,097개 → 1,500개**, 모두 통과

| 테스트 프로젝트 | 리뷰 시점 | 수정 후 |
|---|---|---|
| EF 통합 테스트 | 885 | 1,035 |
| Configuration 통합 테스트 | 210 | 463 |
| 단위 테스트 | 2 | 2 |

리뷰 표의 11개 항목을 모두 고쳤습니다. 각 수정에는 회귀 테스트를 붙였고, 새 테스트가 수정 전 코드에서는 실패한다는 것도 확인했습니다. 예외는 11번(예제 API)으로, 예제에는 테스트 프로젝트가 없어서 앱을 직접 띄워 확인했습니다. 항목별 자세한 설명은 `REVIEW.md` 각 절의 "수정됨" 메모에 있습니다.

---

## 한눈에 보기

| # | 심각도 | 문제 | 수정 | 커밋 |
|---|---|---|---|---|
| 1 | 높음 | 빈 이름 플래그를 만들 수 있어 Key가 겹침 | 이름 규칙을 `FlagNameRules`로 통일하고 빈 이름·공백 문자를 거부 | `560a30a` |
| 2 | 높음 | `CacheTimeLimitInSec` ≤ 0이면 캐시 서비스 생성 시 예외 | 0은 "캐시 끔", 음수는 앱 시작 시 options 검증에서 거부 | `ac36f62` |
| 3 | 중간 | 쓰기 직후에도 이전 IsOn 값이 TTL 동안 캐시에 남음 | 캐시에 세대 번호 도입, 트랜잭션 커밋 시 다시 무효화 | `51054a0` |
| 4 | 중간 | Configuration 백엔드의 Async 메서드가 전부 `NotSupported` | 조회용 Async 메서드 구현, `Evict`/`Clear`는 아무것도 하지 않음 | `1a4dd0a` |
| 5 | 중간 | Configuration 백엔드가 설정의 `Key`를 검증 없이 믿음 | 설정 전체를 검증하고 문제를 한 번에 모아 보고 | `bd00326` |
| 6 | 낮음 | 없는 ID를 Purge하면 `FlagNotDeleted` | `FlagNotFound`를 던지도록 수정 | `b9f2caa` |
| 7 | 낮음 | 중복 외의 `DbUpdateException`을 삼킴 | 원래 예외를 `InnerException`에 담아 `ServerFault`로 던짐 | `56c7bd4` |
| 8 | 낮음 | ReadOnly `ReadAll(parentId, …)`가 `parentId` 무시 | 두 조회 저장소를 상속 구조로 합침 | `d83bdd0` |
| 9 | 낮음 | `GetAllDeleted`에 페이지 검증 없음 | `PaginationRules`로 통일, `pageSize` 상한 1000 | `a21f1c0` |
| 10 | 사소 | 문서 주석·`Area` 문자열 오류, 죽은 코드 | 정정 및 삭제 | `9a4482a` |
| 11 | 사소 | 예제 API가 모든 예외를 500으로 응답 | `IExceptionHandler`로 4xx/500 ProblemDetails 매핑 | `bb28597` |

---

## 업그레이드할 때 확인할 점

라이브러리를 쓰는 쪽에서 동작이 달라질 수 있는 변경입니다. main에 합치거나 패키지를 배포하기 전에 릴리스 노트에 넣는 것을 권합니다.

### 예외가 새로 나거나 종류가 바뀌는 경우

| 변경 | 이전 | 이후 | 항목 |
|---|---|---|---|
| `List`/`GetAllDeleted`(+Async)의 `pageSize` > 1000 | 그대로 조회 | `InvalidPaginationInfo` | 9 |
| `GetAllDeleted`(+Async)의 `pageNumber`/`pageSize` < 1 | 검사 없음 | `InvalidPaginationInfo` | 9 |
| 빈 이름이나 공백 문자가 든 이름으로 `Create` | 생성됨(빈 이름) / `ArgumentNullException`(`null`) | `InvalidFlagName` | 1 |
| 없는 ID로 `Purge` | `FlagNotDeleted` | `FlagNotFound` | 6 |
| 저장 중 중복 외의 DB 오류 | 원인 없이 `ServerFault` | 같은 `ServerFault`, `InnerException`에 원래 `DbUpdateException` | 7 |
| EF: `CacheTimeLimitInSec` 음수 | 요청마다 `ArgumentOutOfRangeException` | 앱 시작 시 `OptionsValidationException` | 2 |
| Configuration: 잘못된 플래그 설정 | 첫 요청에서 오류, 또는 잘못된 Key 그대로 사용 | 서비스 등록 시점에 `InvalidOperationException` | 5 |

"전부 가져오기"용으로 `pageSize: int.MaxValue`를 넘기던 코드는 `PaginationRules.MaxPageSize`를 쓰거나 페이지를 나눠 읽어야 합니다. 이 저장소의 테스트도 같은 이유로 고쳤습니다.

### 예외가 사라지는 경우 (Configuration 백엔드, 항목 4)

- `IFlagService.IsOnAsync`, `IFlagCacheService.IsOnAsync`, `IFlagQueryService`의 Async 메서드 8개는 이제 동기 메서드와 같은 결과를 완료된 `Task`로 돌려줍니다.
  - 동기 메서드가 던지는 예외는 호출 시점이 아니라 `Task` 안에 담겨 옵니다.
  - 이미 취소된 토큰을 넘기면 취소된 `Task`를 돌려줍니다.
- `IFlagCacheService.Evict`/`Clear`는 예외 대신 아무것도 하지 않습니다.
- `IFlagCommandService`(쓰기)는 동기·비동기 모두 그대로 `NotSupported`입니다.

### 설정 의미 변경 (EF 백엔드, 항목 2)

- `UltimateFlags:CacheTimeLimitInSec`가 `0`이면 `IFlagCacheService`가 캐시를 쓰지 않고 매번 DB를 조회합니다.

### 의존성과 DI 등록 (EF 백엔드, 항목 3)

- `UltimateFlags.EF`가 `Microsoft.EntityFrameworkCore.Relational` 10.0.13에 의존합니다. 관계형 DB 프로바이더라면 이미 이 패키지를 쓰고 있습니다.
- `AddUltimateFlags<TContext>`/`AddSingletonUltimateFlags<TContext>`가 앱의 `TContext`에 트랜잭션 인터셉터(`FlagCacheInvalidator`)를 추가합니다.
  - 앱이 넘긴 `optionsAction`은 그대로 먼저 실행됩니다.

### 공개 API 변화

추가:
- `UltimateFlags.Abstraction.Entities.FlagNameRules`: `Pattern`, `ErrorMessage`, `IsValid`
- `UltimateFlags.Abstraction.Services.PaginationRules`: `MaxPageSize`, `ErrorMessage`, `IsValid`
- `UltimateFlags.Utils.FlagCache`: `GetOrRead`, `GetOrReadAsync`, `Evict`, `Invalidate`
- 예외 생성자 `(string? message, Exception? innerException)`
  - 대상: `UltimateFlagsExceptionBase`, `ClientFault`, `ServerFault`, `ServerFault` 5종, `ConcurrencyConflict`, `FlagDuplicateFound`
- Configuration `Repositories.FlagQueryRepository`의 protected 생성자 `(ILogger, FlagsComplex)`

변경:
- Configuration `Repositories.ReadOnly.FlagQueryRepository`가 `Repositories.FlagQueryRepository`를 상속합니다. 클래스 이름과 public 생성자는 그대로입니다.

삭제:
- EF `FlagDbContext`의 `SaveChanges`/`SaveChangesAsync` 오버라이드. `base`만 호출하던 코드라 동작 차이는 없습니다.

주의:
- `FlagCache.Cache`를 직접 `Clear()`/`Remove()`하면 세대 번호가 오르지 않습니다. 그러면 3번의 경쟁 조건 보호를 받지 못하므로 `Invalidate()`/`Evict()`를 쓰세요.

---

## 항목별 요약

### 1. 빈 이름·공백 이름 거부 (`560a30a`)
- 이름 규칙을 `FlagNameRules` 한곳으로 모았습니다. 이름은 비어 있으면 안 되고, `.`과 모든 공백 문자를 쓸 수 없습니다.
- EF 서비스의 `Create`/`CreateAsync`, 그리고 `Flag.Name`·`FlagCreationRequest.Name`의 `[RegularExpression]`이 이 규칙을 씁니다.
- 이미 DB에 들어 있는 빈 이름 플래그는 정리하지 않습니다.
- 테스트: `EF.IntegrationTests/Services/FlagNameValidationTests.cs` (51개)

### 2. `CacheTimeLimitInSec` 0과 음수 (`ac36f62`)
- 0이면 캐시를 쓰지 않습니다. 음수는 `Validate` + `ValidateOnStart`로 거부합니다.
- EF README(영/한)에 이 동작을 적었습니다.
- 테스트: `EF.IntegrationTests/DI/CacheTimeLimitTests.cs` (10개)

### 3. 캐시 무효화 경쟁 조건 (`51054a0`)
- **같은 프로세스 안:** `FlagCache`에 세대 번호를 두어, 읽는 사이에 무효화가 일어났으면 읽은 값을 캐시에 넣지 않습니다.
- **앱 트랜잭션 안:** `FlagCacheInvalidator`(`DbTransactionInterceptor`)가 플래그를 바꾼 트랜잭션을 기억했다가, EF를 통해 커밋되면 캐시를 한 번 더 비웁니다.
- 테스트: `EF.IntegrationTests/Cache/CacheConsistencyTests.cs` (11개, 수정 전 8개 실패)

### 4. Configuration 백엔드 Async 지원 (`1a4dd0a`)
- 새 헬퍼 `CompletedTasks.From`이 동기 결과를 완료된 `Task`로 감쌉니다.
- Configuration README의 `IFlagCacheService` 설명이 틀려 있어서 바로잡았습니다. 이 패키지는 아무것도 캐시하지 않고, `CacheTimeLimitInSec`도 효과가 없습니다.
- 테스트: `Configuration.IntegrationTests/Services/AsyncMethodsTests.cs` (40개, 수정 전 36개 실패)

### 5. Configuration 플래그 설정 검증 (`bd00326`)
- 다음 문제를 찾아냅니다.
  - `Id` 누락·중복
  - 이름 규칙 위반
  - 없는 `ParentId`, `ParentId` 순환
  - `Key` 누락이나 계층과 다른 `Key`
  - 같은 부모 아래 `Key`·`Name` 중복
- 찾은 문제는 모두 모아 `InvalidOperationException` 하나로 알립니다.
- 설정을 다시 읽었는데 잘못되었으면, 로그를 남기고 이전 플래그를 유지합니다.
- 테스트: `Configuration.IntegrationTests/Config/FlagsConfigurationValidationTests.cs` (51개)

### 6. 없는 플래그 Purge (`b9f2caa`)
- 삭제 여부와 관계없이 조회한 뒤, 플래그가 없으면 `FlagNotFound`, 삭제되지 않은 플래그면 `FlagNotDeleted`를 던집니다.
- 테스트: `EF.IntegrationTests/Features/PurgeErrors.feature` (4개)

### 7. 저장 실패 원인 보존 (`56c7bd4`)
- `FlagManager.SaveChanges(Async)`는 중복이 아닌 `DbUpdateException`을 다시 던집니다.
- 서비스는 `SaveChangesOrThrow(Async)`로 이 예외를 `ServerFault`의 `InnerException`에 담습니다.
- 테스트: `EF.IntegrationTests/Features/SaveFailure.feature`

### 8. ReadOnly `ReadAll` (`d83bdd0`)
- 거의 같던 두 조회 저장소를 상속 구조로 합쳐 조회 코드를 하나만 둡니다.
- 테스트: `Configuration.IntegrationTests/Repositories/FlagQueryRepositoryTests.cs` (18개, 수정 전 8개 실패)

### 9. 페이지 검증 (`a21f1c0`)
- `PaginationRules`로 네 조회 서비스(EF·Configuration × Scoped·Singleton)의 `List`/`GetAllDeleted`(+Async)를 같은 규칙으로 검사합니다.
- 오류 메시지에 허용 범위를 적습니다.
- 테스트: `PaginationValidationTests` (EF 72개, Configuration 144개)

### 10. 주석·`Area`·죽은 코드 (`9a4482a`)
- 서비스와 매니저의 `Area` 문자열, `IFlagCommandService`/`IFlagQueryService` 문서 주석을 정정했습니다.
- `FlagDbContext`의 사용하지 않는 코드를 지웠습니다.

### 11. 예제 API 예외 매핑 (`bb28597`)
- 두 예제에 `UltimateFlagsExceptionHandler`를 추가했습니다. 매핑은 다음과 같습니다.

  | 예외 | 상태 |
  |---|---|
  | `FlagNotFound` | 404 |
  | `FlagDuplicateFound`, `ConcurrencyConflict`, `FlagDeleted`, `FlagNotDeleted` | 409 |
  | `NotSupported` | 405 |
  | 그 밖의 `ClientFault` | 400 |
  | `ServerFault` | 500 |

- `ServerFault`의 메시지는 응답에 넣지 않고 로그에만 남깁니다.
- 두 예제를 실제로 띄워 확인했습니다. 수정 전에는 같은 요청이 본문 없는 500으로 응답했습니다.

---

## 남은 한계와 후속 과제

이번 수정에서 의도적으로 다루지 않은 부분입니다.

- **캐시가 TTL이 지나야 반영되는 경우가 남아 있습니다.**
  - EF 밖에서 커밋된 트랜잭션: `DbTransaction`을 직접 커밋하거나 `TransactionScope`를 쓰는 경우
  - 같은 DB를 쓰는 다른 프로세스에서 바꾼 경우
  - EF README에 적어 두었습니다. 여러 인스턴스를 운영한다면 분산 무효화(예: 메시지 브로커)를 따로 검토해야 합니다.
- **이미 저장된 빈 이름 플래그:** 새로 만드는 것은 막았지만, 기존 데이터는 별도 마이그레이션으로 정리해야 합니다.
- **설계 관련 참고 4건** (`REVIEW.md` 끝, 버그 아님):
  - 소프트 삭제된 플래그도 이름을 점유함
  - Delete(하위 트리 전체)와 Restore(대상과 조상만)가 비대칭임
  - 대소문자 처리가 백엔드마다 다름
  - `_RestoreAsync` 안에 동기 DB 호출이 있음
- **예제 API 테스트:** 예제에는 테스트 프로젝트가 없어서 예외 매핑은 수동으로만 확인했습니다.
