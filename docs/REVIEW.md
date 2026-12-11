# 코드 리뷰 결과

- 대상: `wip` 브랜치 (`a1f6a4a`), 라이브러리 4개 프로젝트(`UltimateFlags.Abstraction`, `UltimateFlags`, `UltimateFlags.EF`, `UltimateFlags.Configuration`)와 예제 API
- 기준일: 2026-12-10
- 테스트 현황: `dotnet test UltimateFlags.slnx` 기준 전체 1,097개 통과 (EF 통합 885, Configuration 통합 210, 단위 2)
- "재현됨" 표시는 SQLite in-memory 스크래치 프로그램으로 실제 동작을 확인했다는 뜻입니다.
- 수정 내역과 업그레이드 시 확인할 점은 [`REVIEW-FIXES.md`](REVIEW-FIXES.md)에 정리했습니다.

## 요약

| # | 심각도 | 내용 | 재현 |
|---|---|---|---|
| 1 | 높음 | ~~빈 이름(`""`) 플래그를 만들 수 있고, 그 자식의 Key가 루트 플래그 Key와 겹쳐 계층 판정이 깨짐~~ **수정됨** | 재현됨 |
| 2 | 높음 | ~~`CacheTimeLimitInSec`를 0 이하로 설정하면 `IFlagCacheService` 생성 시 예외 발생~~ **수정됨** | 재현됨 |
| 3 | 중간 | ~~IsOn 캐시 무효화 경쟁 조건: 쓰기 직후에도 이전 값이 TTL 동안 캐시에 남을 수 있음~~ **수정됨** | 코드 분석 |
| 4 | 중간 | ~~Configuration 백엔드의 모든 `*Async` 메서드가 `NotSupported`를 던짐~~ **수정됨** | 코드 분석 |
| 5 | 중간 | ~~Configuration 백엔드가 설정 파일의 `Key`를 그대로 믿음 (Name/Parent와 일치 검증 없음)~~ **수정됨** | 코드 분석 |
| 6 | 낮음 | ~~존재하지 않는 ID로 `Purge`하면 문서와 달리 `FlagNotFound`가 아닌 `FlagNotDeleted` 발생~~ **수정됨** | 재현됨 |
| 7 | 낮음 | ~~중복 외의 `DbUpdateException`을 삼키고 0을 반환해 원인 예외가 사라짐~~ **수정됨** | 코드 분석 |
| 8 | 낮음 | ~~ReadOnly `FlagQueryRepository.ReadAll(parentId, …)`가 `parentId`를 무시함 (현재 호출부 없음)~~ **수정됨** | 코드 분석 |
| 9 | 낮음 | ~~`GetAllDeleted`에 페이지 정보 검증 없음 (`List`에는 있음)~~ **수정됨** | 코드 분석 |
| 10 | 사소 | ~~문서 주석, `Area` 문자열의 복사·붙여넣기 오류~~ **수정됨** | 코드 분석 |
| 11 | 사소 | ~~예제 API에 예외 매핑이 없어 `ClientFault`도 500으로 응답~~ **수정됨** | 코드 분석 |

---

## 1. [높음] 빈 이름 플래그 허용 → Key 충돌과 계층 판정 오류 (재현됨)

> **수정됨 (2026-12-10)**
> - 이름 규칙을 `UltimateFlags.Abstraction/Entities/FlagNameRules.cs` 한곳으로 모았습니다. 이름은 비어 있으면 안 되고 `.`과 모든 공백 문자(탭, 개행 포함)를 쓸 수 없습니다.
> - Scoped/Singleton `FlagCommandService`의 `Create`/`CreateAsync`는 `FlagNameRules.IsValid`로 검사합니다. `null` 이름도 `ArgumentNullException` 대신 `InvalidFlagName`이 납니다.
> - `Flag.Name`과 `FlagCreationRequest.Name`의 `[RegularExpression]`도 같은 규칙을 씁니다. 이 속성은 빈 문자열을 항상 통과시키므로 실제 방어선은 서비스 검사입니다. `Flag.Key` 패턴도 빈 값과 모든 공백 문자를 막도록 맞췄습니다.
> - EF README(영/한)에 이름 규칙을 추가했습니다.
> - 회귀 테스트로 `Tests/UltimateFlags.EF.IntegrationTests/Services/FlagNameValidationTests.cs`(51개)를 추가했습니다. 잘못된 이름 10가지를 Scoped/Singleton, 동기/비동기로 검사하고 DB에 아무것도 생기지 않는지 확인합니다. 정상 이름(대조군)과 `FlagNameRules.IsValid` 자체도 검사합니다.
> - 이미 DB에 들어가 있는 빈 이름 플래그는 정리하지 않습니다. 필요하면 별도 마이그레이션으로 처리해야 합니다.

**위치**
- `UltimateFlags.EF/Services/FlagCommandService.cs:44-54`, `:166-176` (`_validateFlagName`)
- `UltimateFlags.EF/Services/Singleton/FlagCommandService.cs:48-58`, `:201-211`
- `UltimateFlags/Converters/FlagConverter.cs:14-24`
- `UltimateFlags.Abstraction/Entities/Flag.cs:13`, `Contracts/FlagCreationRequest.cs:7` (정규식 `^[^ .]*$`도 빈 문자열 허용)

**문제**
이름 검증은 `.`과 공백만 막고 빈 문자열은 통과시킵니다. 그런데 `ToEntity`는 부모 Key가 비어 있으면 구분자를 붙이지 않습니다. 그래서 빈 이름의 루트 플래그(Key `""`) 아래에 `x`를 만들면 자식의 Key가 `"x"`가 되어 루트 플래그 `x`와 구별되지 않습니다.

**재현 결과**
```
[1] empty-name root created: key=''
[1] child of empty root: key='x', parent IsOn=false, IsOn('x')=True   ← 부모가 OFF인데 ON
[1] root 'x' create -> FlagCreationFailed                              ← FlagDuplicateFound도 아님
```
- 부모가 꺼져 있어도 `IsOn("x")`가 `true`를 반환합니다. Key에서 조상 목록을 만들 때 부모(`""`)가 빠지기 때문입니다.
- 이후 루트 `x`를 만들면 Key 유니크 인덱스에 걸립니다. `Exists(name, parentId)` 검사는 통과하므로 `FlagDuplicateFound`가 아닌 원인 불명의 `FlagCreationFailed`가 납니다.
- `Name`이 `null`로 들어오면(JSON 바인딩 등) `Regex.IsMatch`가 `ArgumentNullException`을 던집니다.

**제안**
`string.IsNullOrWhiteSpace(name)`이면 `InvalidFlagName`을 던지고, 정규식도 `^[^ .]+$`로 바꿉니다. 탭이나 개행 같은 공백 문자 전체를 막으려면 `\s`를 쓰는 것이 좋습니다.

## 2. [높음] `CacheTimeLimitInSec <= 0`이면 캐시 서비스 생성 실패 (재현됨)

> **수정됨 (2026-12-10)**
> - `0`은 "캐시 사용 안 함"으로 정의했습니다. Scoped/Singleton `FlagCacheService`는 캐시를 거치지 않고 매번 `IFlagManager.IsOn`을 호출합니다.
> - 음수는 options 검증(`Validate` + `ValidateOnStart`)에서 거부합니다. 호스트를 쓰면 앱 시작 시, 아니면 처음 options를 읽을 때 `OptionsValidationException`이 납니다. 전처럼 요청마다 `ArgumentOutOfRangeException`이 나지는 않습니다.
> - `UltimateFlagConfiguration.CacheTimeLimitInSec`에 문서 주석을, EF README(영/한)에 0과 음수의 의미를 추가했습니다.
> - 회귀 테스트로 `Tests/UltimateFlags.EF.IntegrationTests/DI/CacheTimeLimitTests.cs`(10개)를 추가했습니다. 0일 때 DB 변경이 바로 보이는지, 대조군인 60초일 때 캐시가 유지되는지, 음수가 거부되는지를 Scoped/Singleton, 동기/비동기로 검증합니다.

**위치**
- `UltimateFlags.EF/Services/FlagCacheService.cs:34-40`
- `UltimateFlags.EF/Services/Singleton/FlagCacheService.cs:32-37`
- `UltimateFlags.Abstraction/Config/UltimateFlagConfiguration.cs:9`

**문제**
`AbsoluteExpirationRelativeToNow`는 양수여야 합니다. 캐시를 끄려고 `0`을 넣는 것은 흔한 설정인데, 이 경우 생성자에서 예외가 납니다. Scoped 모드에서는 요청마다, Singleton 모드에서는 첫 해석 시점에 실패합니다.

**재현 결과**
```
[2] CacheTimeLimitInSec=0 -> ArgumentOutOfRangeException: The relative expiration value must be positive.
```

**제안**
`ValidateDataAnnotations()`/`ValidateOnStart()`로 시작 시점에 검증하거나, `0`을 "캐시 사용 안 함"으로 정의하고 이 경우 `IFlagManager.IsOn`을 바로 호출합니다.

## 3. [중간] IsOn 캐시 무효화 경쟁 조건

> **수정됨 (2026-12-10)**
> - **같은 프로세스 안의 경쟁 조건:** `FlagCache`(`UltimateFlags/Utils/FlagCache.cs`)에 세대 번호를 넣었습니다.
>   - `Invalidate()`와 `Evict()`는 세대 번호를 올린 뒤 캐시를 비웁니다.
>   - 새 `GetOrRead`/`GetOrReadAsync`는 읽기 시작할 때의 세대 번호를 기억해 두고, 읽는 사이에 무효화가 있었으면 결과를 캐시에 넣지 않습니다. 세대 번호 확인과 저장은 같은 잠금 안에서 일어납니다.
>   - Scoped/Singleton `FlagCacheService`의 `IsOn`/`IsOnAsync`/`Evict`/`Clear`가 모두 이 메서드들을 씁니다.
> - **앱 트랜잭션:** 새 `FlagCacheInvalidator`(`UltimateFlags.EF/Db/FlagCacheInvalidator.cs`, `DbTransactionInterceptor`)를 추가했습니다.
>   - 쓰기가 트랜잭션 안에서 일어나면 그 트랜잭션 Id를 기억했다가, EF를 통한 커밋 직후 캐시를 한 번 더 비웁니다.
>   - 롤백이나 실패 시에는 기억만 지웁니다.
>   - DI 등록이 이 인터셉터를 앱의 `TContext`에 추가합니다. 이를 위해 `UltimateFlags.EF`에 `Microsoft.EntityFrameworkCore.Relational` 의존성을 추가했습니다.
> - **남은 한계:** `DbTransaction`을 직접 커밋하거나 `TransactionScope`를 쓰는 경우, 그리고 다른 프로세스의 변경은 TTL이 지나야 반영됩니다. EF README(영/한)에 적었습니다.
> - **회귀 테스트:** `Tests/UltimateFlags.EF.IntegrationTests/Cache/CacheConsistencyTests.cs`(11개)를 추가했습니다.
>   - 조회 도중 무효화가 일어나면 결과를 캐시하지 않는지 확인합니다. Scoped/Singleton, 동기/비동기와 대조군을 포함합니다.
>   - 트랜잭션 안에서 바꾼 값이 커밋 후 보이는지 확인합니다. `ExecuteUpdate`/`SaveChanges` 경로, 동기/비동기 커밋을 다룹니다. SQLite 파일 DB에 연결 두 개를 써서 검증합니다.
>   - 롤백한 경우도 확인합니다.
>   - 수정 전에는 8개가 실패했습니다.

**위치**
- `UltimateFlags.EF/Managers/FlagManager.cs:670-673` (`_InvalidateCache`)
- `UltimateFlags.EF/Services/FlagCacheService.cs:43-51`, `Singleton/FlagCacheService.cs:40-70`

**문제**
`GetOrCreate`의 팩토리가 DB에서 값을 읽은 뒤 캐시에 넣기 전에 다른 요청이 쓰기와 `Cache.Clear()`를 끝내면, 이전 값이 다시 캐시에 들어가 `CacheTimeLimitInSec` 동안 남습니다. 주석에는 "다른 프로세스는 TTL까지 stale"이라고만 되어 있지만, 같은 프로세스 안에서도 같은 일이 생깁니다.

DI 주석에 따르면 라이브러리는 앱의 DbContext와 트랜잭션을 공유합니다. 그래서 앱이 명시적 트랜잭션을 쓰면 `SaveChanges`나 `ExecuteUpdate`(Enable/Disable) 직후, 커밋 전에 캐시가 비워집니다. 그 사이 다른 요청이 커밋 전 값을 읽어 캐시할 수 있습니다.

**제안**
최소한 README에 "쓰기 직후에도 최대 TTL 동안 이전 값이 보일 수 있음"을 명시합니다. 근본적으로 막으려면 세대 번호(generation counter)를 두고, 팩토리 시작 시점의 세대가 바뀌었으면 결과를 캐시하지 않는 방식을 쓸 수 있습니다.

## 4. [중간] Configuration 백엔드의 Async 메서드가 전부 `NotSupported`

> **수정됨 (2026-12-10)**
> - Scoped와 Singleton의 `IFlagService.IsOnAsync`, `IFlagCacheService.IsOnAsync`, `IFlagQueryService`의 `*Async` 8개를 구현했습니다. 새 헬퍼 `UltimateFlags.Configuration/Utils/CompletedTasks.cs`가 동기 메서드 결과를 완료된 `Task`로 돌려줍니다. ReadOnly 변형은 같은 서비스 클래스를 쓰므로 함께 해결됩니다.
>   - 동기 메서드가 던진 예외(`FlagNotFound`, `InvalidPaginationInfo` 등)는 호출 시점에 던지지 않고 실패한 `Task`에 담아 돌려줍니다.
>   - 이미 취소된 토큰이 들어오면 취소된 `Task`를 돌려줍니다.
> - 캐시가 없으므로 `IFlagCacheService.Evict`/`Clear`는 아무것도 하지 않습니다. 쓰기 메서드(`IFlagCommandService`)는 동기·비동기 모두 그대로 `NotSupported`입니다.
> - Configuration README(영/한)의 `IFlagCacheService` 설명이 "메모리 캐시를 쓰고 `CacheTimeLimitInSec`로 유지 시간을 정한다"고 잘못 적혀 있어서 바로잡았습니다. 이 패키지는 아무것도 캐시하지 않고 해당 설정도 효과가 없습니다. Async 지원 내용도 README에 추가했습니다.
> - 회귀 테스트로 `Tests/UltimateFlags.Configuration.IntegrationTests/Services/AsyncMethodsTests.cs`(10개 × 등록 방식 4가지 = 40개)를 추가했습니다. 수정 전에는 쓰기 메서드가 `NotSupported`인지 확인하는 테스트를 뺀 36개가 실패했습니다.

**위치**
- `UltimateFlags.Configuration/Services/FlagService.cs:27-30`
- `UltimateFlags.Configuration/Services/FlagQueryService.cs:110-161`
- `UltimateFlags.Configuration/Services/FlagCacheService.cs:27-40` 및 `Services/Singleton/*`

**문제**
`IFlagService.IsOnAsync`, `IFlagQueryService.GetAsync` 같은 조회 메서드는 메모리 안의 데이터만 읽으므로 비동기로 제공할 수 있습니다. 그런데도 전부 예외를 던집니다. 같은 추상화(`UltimateFlags.Abstraction`)에 맞춰 짠 코드가 백엔드를 EF에서 Configuration으로 바꾸면 런타임에 실패합니다. `IFlagCacheService.Evict`/`Clear`도 캐시가 없으므로 예외보다는 no-op이 자연스럽습니다.

**제안**
조회 계열은 `Task.FromResult(동기 결과)`로 구현하고, `Evict`/`Clear`는 아무것도 하지 않게 합니다. 쓰기 계열만 `NotSupported`로 남깁니다.

## 5. [중간] Configuration 백엔드가 설정의 `Key`를 검증하지 않음

> **수정됨 (2026-12-10)**
> - `FlagsConfigExtensions.GetFlagsComplex`가 플래그 사전을 만들기 전에 설정 전체를 검사합니다. 잡아내는 문제는 다음과 같습니다.
>   - `Id` 누락·중복
>   - 이름 규칙(`FlagNameRules`) 위반
>   - 존재하지 않는 `ParentId`
>   - `ParentId` 순환
>   - `Key` 누락, 또는 `Key`가 계층을 따라 이어 붙인 `Name`과 다름(기대값을 함께 표시)
>   - 같은 부모 아래 `Key`·`Name` 중복
> - 문제는 첫 번째에서 멈추지 않고 모두 모아 `InvalidOperationException` 하나로 알립니다. 메시지에 `Flags[i] ('이름')` 형태로 위치가 표시됩니다.
> - `AddUltimateFlags`/`AddSingletonUltimateFlags`도 등록 시점에 설정을 검사하므로, 잘못된 설정은 첫 요청이 아니라 앱 시작 때 드러납니다. ReadOnly 변형은 원래 등록 시점에 플래그를 만들었습니다.
> - 다시 읽은 설정이 잘못되면 전처럼 로그를 남기고 이전 플래그를 유지합니다. options validator를 쓰지 않은 이유는 설정을 다시 읽는 콜백 안에서 예외가 터지기 때문입니다.
> - Configuration README(영/한)에 검증 규칙을 추가했습니다. 예제 `UltimateFlags.Configuration.Api`가 새 검증을 통과해 정상적으로 시작되는 것도 확인했습니다.
> - 회귀 테스트로 `Tests/UltimateFlags.Configuration.IntegrationTests/Config/FlagsConfigurationValidationTests.cs`(51개)를 추가했습니다. 잘못된 설정 11종을 등록 방식 4가지 모두에서 검사하고, 문제를 한 번에 모두 알리는지, 정상 설정이 통과하는지, `Key`가 어긋난 설정을 다시 읽으면 이전 플래그가 유지되는지도 확인합니다.

**위치**
- `UltimateFlags.Configuration/Config/FlagsConfigExtensions.cs:24-51`

**문제**
`Key`는 설정 파일 값을 그대로 쓰고 `ParentId`/`Name`과 맞는지 확인하지 않습니다. `IsOn`은 Key 문자열만으로 조상을 찾기 때문에, 오타 하나로 부모 플래그가 무시되거나 엉뚱한 플래그가 부모로 판정됩니다. 그 밖의 오류는 모두 `ToDictionary`/인덱서의 일반 예외로 나타납니다(중복 Id/Key/Name은 `ArgumentException`, 없는 부모는 `KeyNotFoundException`). `Id`를 빠뜨리면 `Guid.Empty`가 되어 중복 오류로 보입니다. `FlagsComplexProvider`는 지연 생성되므로 이 오류는 앱 시작이 아니라 첫 요청에서 드러납니다.

**제안**
빌드할 때 `flag.Key == parent.Key + "." + flag.Name`(루트는 `Name`)을 검증하고, 어느 플래그가 왜 잘못됐는지 알려주는 메시지를 던집니다. 아예 Key를 설정에서 받지 않고 계산하는 방법도 있습니다.

## 6. [낮음] 존재하지 않는 ID로 Purge하면 `FlagNotDeleted` (재현됨)

> **수정됨 (2026-12-10)**: `_Purge`/`_PurgeAsync`가 이제 삭제 여부와 상관없이(`deleted: null`) 조회합니다. 플래그가 없으면 `FlagNotFound`, 소프트 삭제되지 않았으면 `FlagNotDeleted`를 던집니다(`Area` 오기는 10번에서 이미 수정). 회귀 테스트로 `Tests/UltimateFlags.EF.IntegrationTests/Features/PurgeErrors.feature`(없는 ID / 삭제되지 않은 플래그 × 동기/비동기, 4개)를 추가했습니다.

**위치**
- `UltimateFlags.EF/Managers/FlagManager.cs:754-761`, `:787-794`

**문제**
`IFlagCommandService.Purge` 문서에는 "없으면 `FlagNotFound`"라고 되어 있지만, 실제로는 `Read(id, deleted: true)`가 null이면 무조건 `FlagNotDeleted`를 던집니다. API 사용자가 404와 409를 구분할 수 없습니다. 같은 위치의 `Area`도 `Delete(id)`로 잘못 적혀 있습니다.

**재현 결과**
```
[3] Purge(unknown id) -> FlagNotDeleted
```

**제안**
`deleted: null`로 조회한 뒤 null이면 `FlagNotFound`, 삭제되지 않은 상태면 `FlagNotDeleted`를 던집니다. `_Restore`가 이미 이 방식입니다.

## 7. [낮음] 중복 외의 `DbUpdateException`이 사라짐

> **수정됨 (2026-12-10)**
> - `FlagManager.SaveChanges`/`SaveChangesAsync`는 중복이 아닌 `DbUpdateException`을 0으로 바꾸지 않고 그대로 다시 던집니다.
> - 서비스는 새 확장 메서드 `SaveChangesOrThrow`/`SaveChangesOrThrowAsync`(`UltimateFlags.EF/Managers/FlagManagerExtensions.cs`)로 저장합니다. 저장이 실패하면 그 작업의 `ServerFault`(`FlagCreationFailed` 등)를 던지고, 원래 `DbUpdateException`을 `InnerException`에 담습니다. 저장된 행이 0개일 때는 전처럼 `InnerException` 없이 같은 예외를 던집니다.
> - `UltimateFlagsExceptionBase`, `ClientFault`, `ServerFault`, 서버 예외 5종, `ConcurrencyConflict`, `FlagDuplicateFound`에 `(message, innerException)` 생성자를 추가했습니다. `ConcurrencyConflict`와 `FlagDuplicateFound`도 원인 예외를 담습니다.
> - 회귀 테스트로 `Tests/UltimateFlags.EF.IntegrationTests/Features/SaveFailure.feature`를 추가했습니다. 부모만 소프트 삭제된 상태에서 Purge하면 FK 위반이 나는데, 이 시나리오를 동기/비동기로 검증합니다.

**위치**
- `UltimateFlags.EF/Managers/FlagManager.cs:316-330`, `:647-664`

**문제**
중복이 아닌 DB 오류(FK 위반, 제약 위반 등)는 로그만 남기고 `0`을 반환합니다. 서비스는 이를 `FlagCreationFailed` 같은 예외로 바꾸지만 `InnerException`이 없어 호출자는 원인을 알 수 없습니다. 예외 클래스들에 `(message, innerException)` 생성자도 없습니다.

**제안**
예외 기반 클래스에 inner exception 생성자를 추가하고 `ServerFault`에 원인을 실어 던집니다.

## 8. [낮음] ReadOnly `ReadAll(parentId, deleted)`가 `parentId`를 무시함

> **수정됨 (2026-12-10)**
> - 리뷰 제안대로 두 저장소를 하나로 합쳤습니다.
>   - 조회 코드는 `Repositories/FlagQueryRepository.cs`에만 둡니다. 이 클래스에 `(ILogger, FlagsComplex)`를 받는 protected 생성자를 추가했습니다. DI는 public 생성자만 보므로, 일반 등록에서는 지금처럼 `FlagsComplexProvider` 생성자가 쓰입니다.
>   - `Repositories/ReadOnly/FlagQueryRepository.cs`는 이 클래스를 상속하고 생성자만 가집니다. 그래서 `ReadAll(parentId, deleted)`도 `parentId`로 거릅니다. 두 클래스 이름과 public 생성자는 그대로입니다.
> - 회귀 테스트로 `Tests/UltimateFlags.Configuration.IntegrationTests/Repositories/FlagQueryRepositoryTests.cs`를 추가했습니다. 루트, 자식, 손자, 리프, 없는 부모를 `deleted`의 세 값으로 조회하는 9개 경우를 일반·ReadOnly 저장소에서 각각 돌려 18개입니다. 수정 전에는 ReadOnly 쪽 8개가 실패했습니다. 나머지 한 경우("A의 삭제된 자식")는 삭제된 플래그가 하나뿐이라 우연히 통과했습니다.

**위치**
- `UltimateFlags.Configuration/Repositories/ReadOnly/FlagQueryRepository.cs:77-94`

**문제**
일반 버전(`Repositories/FlagQueryRepository.cs:89`)에는 `flag.ParentId == parentId` 조건이 있지만, ReadOnly 버전에는 빠져 있어 모든 플래그를 반환합니다. 지금은 Configuration `FlagManager`가 이 메서드를 부르지 않아 드러나지 않지만, 나중에 쓰면 바로 버그가 됩니다. 두 파일이 생성자만 빼고 거의 같으므로 하나로 합치는 편이 안전합니다.

## 9. [낮음] `GetAllDeleted`에 페이지 정보 검증 없음

> **수정됨 (2026-12-10)**
> - 새 `UltimateFlags.Abstraction/Services/PaginationRules.cs`에 페이지 규칙을 모았습니다. `pageNumber`는 1 이상, `pageSize`는 1 이상 `MaxPageSize`(1000) 이하입니다.
> - EF와 Configuration, Scoped와 Singleton 서비스 네 곳의 `List`/`ListAsync`/`GetAllDeleted`/`GetAllDeletedAsync`가 모두 이 규칙으로 검사합니다. 어기면 `InvalidPaginationInfo`를 던지고, 메시지에 허용 범위를 적습니다. 서비스마다 있던 `_IsValidPaginationInfo`는 지웠습니다.
> - **동작 변경:** `pageSize`가 1000을 넘는 호출은 이제 예외를 받습니다. 기존 테스트가 "전부 가져오기"용으로 `pageSize: int.MaxValue`를 쓰고 있어서 `PaginationRules.MaxPageSize`로 바꿨습니다.
> - `IFlagQueryService`의 문서 주석과 EF·Configuration README(영/한)에 규칙을 적었습니다.
> - 회귀 테스트로 `PaginationValidationTests`를 추가했습니다. 페이지 값 9가지 × 두 조회 메서드 × 동기/비동기로 구성되며, EF는 Scoped/Singleton에서 72개, Configuration은 등록 방식 4가지에서 144개입니다.
>   - 수정 전에는 유효하지 않은 경우가 모두 실패했습니다(EF 48개, Configuration 96개).
>   - 이 가운데 `List`의 1 미만 경우는 기존에도 예외를 던졌습니다. 새 오류 메시지를 확인하기 때문에 실패한 것입니다.

**위치**
- `UltimateFlags.EF/Services/FlagQueryService.cs:78`, `:167` (Singleton과 Configuration도 같음)

**문제**
`List`/`ListAsync`는 `pageNumber > 0 && pageSize > 0`을 검사해 `InvalidPaginationInfo`를 던지는데, `GetAllDeleted`는 검사하지 않습니다. 두 메서드 모두 `pageSize` 상한도 없습니다.

## 10. [사소] 문서 주석과 `Area` 문자열 오류

> **수정됨 (2026-12-10)**: 아래 항목을 모두 고쳤습니다. 추가로 `GetRequired(name, parentId)`/`GetRequired(key)`의 예외 설명("ID does not exist")과 `isOn` 파라미터 설명도 바로잡았습니다. `FlagDbContext`의 private 죽은 코드와, 그 코드를 호출하지 않는 `SaveChanges`/`SaveChangesAsync` 오버라이드는 삭제했습니다. 다만 `protected const ConcurrencyToken`과 제네릭 파라미터 `TContext`는 공개 API라서, 파생 클래스 호환성을 위해 남겨 두었습니다.

- `IFlagCommandService.cs:22`, `:138`: "Only name may be updated."라고 되어 있지만 실제로 바꿀 수 있는 것은 `IsOn`과 `Description`이고, Name은 바꿀 수 없습니다.
- `IFlagQueryService.cs:73-78`, `:164-169`: `List`에 없는 ParentId 파라미터를 설명합니다. `Area` 문자열에도 존재하지 않는 `rootId`가 있습니다.
- `FlagManager.cs`: `Enable(key)`/`Disable(key)`/`EnableAsync(key)`/`DisableAsync(key)`의 `Area`가 `(id)`로, `_Restore`/`_RestoreAsync`의 첫 `Area`가 `_Delete(id)`로 적혀 있습니다.
- `FlagCommandService.PurgeAsync`/`RestoreAsync`의 `Area`가 `nameof(Purge)`/`nameof(Restore)`를 씁니다.
- `FlagDbContext.cs:69-101`: 호출되지 않는 `_UpdateConcurrencyTokens`(todo 포함)와 주석 처리된 코드, 쓰이지 않는 `ConcurrencyToken` 상수, 쓰이지 않는 제네릭 파라미터 `TContext`가 남아 있습니다.

## 11. [사소] 예제 API에 예외 → HTTP 상태 매핑 없음

> **수정됨 (2026-12-10)**
> - 두 예제(`Examples/UltimateFlags.EF.Api`, `Examples/UltimateFlags.Configuration.Api`)에 `Utils/UltimateFlagsExceptionHandler.cs`(`IExceptionHandler`)를 추가했습니다. `HostingExtensions`에서 `AddProblemDetails()`, `AddExceptionHandler<...>()`, `UseExceptionHandler()`로 등록합니다.
> - 라이브러리 예외를 상태 코드와 ProblemDetails로 바꿉니다. `title`에는 예외의 Reason을 넣습니다.
>
>   | 예외 | 상태 |
>   |---|---|
>   | `FlagNotFound` | 404 |
>   | `FlagDuplicateFound`, `ConcurrencyConflict`, `FlagDeleted`, `FlagNotDeleted` | 409 |
>   | `NotSupported` (Configuration 백엔드의 쓰기) | 405 |
>   | 그 밖의 `ClientFault` (`FlagParentNotFound`, `InvalidFlagName`, `InvalidPaginationInfo`, `InvalidTimeRange`) | 400 |
>   | `ServerFault` | 500 |
>
> - `ClientFault`는 메시지를 `detail`에 넣고 Information으로 로그를 남깁니다. 메시지 없이 생성된 예외에는 .NET 기본 문구가 들어가므로 `detail`을 비웁니다.
> - `ServerFault`는 메시지와 InnerException에 DB 정보가 있을 수 있어서 응답에는 넣지 않고 Error 로그에만 남깁니다. 라이브러리 밖의 예외는 기본 처리에 맡깁니다.
> - 두 예제를 실제로 띄워 확인했습니다. EF 예제는 복사한 DB를 썼습니다.
>   - 수정 후: 페이지 정보 오류 400, 없는 플래그 404, 중복 생성 409, 없는 부모 400, Configuration의 쓰기 405가 ProblemDetails로 왔습니다.
>   - 수정 전 Configuration 예제는 같은 요청에 본문 없는 500을 돌려줬습니다.
>   - 예제에는 테스트 프로젝트가 없어서 자동 테스트는 추가하지 않았습니다.

**위치**
- `Examples/*/Utils/HostingExtensions.cs`

**문제**
`FlagNotFound`나 `FlagDuplicateFound` 같은 `ClientFault`가 모두 500으로 응답됩니다. 예제는 사용자가 그대로 복사해 쓰기 쉬우므로, `IExceptionHandler`로 `ClientFault`는 4xx, `ConcurrencyConflict`는 409로 매핑하는 예시를 넣어두면 좋습니다.

---

## 설계 관련 참고 (버그 아님)

- **소프트 삭제된 플래그도 이름을 점유합니다.** Key/(ParentId, Name) 유니크 인덱스가 삭제된 행까지 포함하므로, 같은 이름으로 다시 만들려면 먼저 Purge해야 합니다. 동작은 일관되지만 `FlagDuplicateFound`만 보고는 이유를 알기 어려우므로 문서나 예외 메시지에 적어두는 것을 권합니다.
- **Delete와 Restore가 비대칭입니다.** Delete는 하위 트리 전체를 삭제하지만, Restore는 대상과 조상만 복구합니다(문서화되어 있음). 하위 트리를 함께 복구하는 옵션이 있으면 편할 수 있습니다.
- **대소문자 처리가 백엔드마다 다릅니다.** Key 조회와 `List` 검색은 EF에서는 DB 콜레이션(SQL Server 기본은 대소문자 무시, SQLite는 구분)을 따르고, Configuration에서는 ordinal(구분)입니다. 그래서 백엔드에 따라 `IsOn("Feature.A")` 결과가 달라질 수 있습니다.
- **`_RestoreAsync` 안에서 동기 DB 호출을 합니다.** `_restoreAncestors`가 동기 `Get`을 호출합니다(`FlagManager.cs:910-924`, todo로 표시됨).
