using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using UltimateFlags.Abstraction.Contracts;
using UltimateFlags.Abstraction.Entities;
using UltimateFlags.Abstraction.Exceptions.ClientFaults;
using UltimateFlags.Abstraction.Exceptions.ServerFaults;
using UltimateFlags.Abstraction.Services;
using UltimateFlags.Converters;
using UltimateFlags.EF.Managers;

namespace UltimateFlags.EF.Services.Singleton;

internal class FlagCommandService : IFlagCommandService
{
    private readonly ILogger<FlagCommandService> _logger;

    private readonly IServiceScopeFactory _serviceScopeFactory;

    public FlagCommandService(
        ILogger<FlagCommandService> logger,
        IServiceScopeFactory serviceScopeFactory)
    {
        _logger = logger;
        _serviceScopeFactory = serviceScopeFactory;
    }

    public FlagResponse Create(FlagCreationRequest creationRequest)
    {
        _validateFlagName();

        using IServiceScope serviceScope = _serviceScopeFactory.CreateScope();
        IFlagManager flagManager = serviceScope.ServiceProvider.GetRequiredService<IFlagManager>();

        string parentKey = _getParentKey(flagManager, creationRequest.ParentId);

        if (flagManager.Exists(creationRequest.Name, creationRequest.ParentId, deleted: null))
        {
            throw new FlagDuplicateFound { Area = $"{nameof(FlagCommandService)}.{nameof(Create)}(creationRequest)", };
        }

        Flag createdEntity = flagManager.Create(creationRequest.ToEntity(parentKey));

        flagManager
            .SaveChangesOrThrow(
                inner =>
                    new FlagCreationFailed(null, inner)
                    {
                        Area = $"{nameof(FlagCommandService)}.{nameof(Create)}(creationRequest)",
                    });

        return createdEntity.ToContract();

        void _validateFlagName()
        {
            string name = creationRequest.Name;
            if (Regex.IsMatch(name, "[. ]"))
            {
                throw new InvalidFlagName("Flag name may not have the following characters: dot(.), space(' ').")
                {
                    Area = $"{nameof(FlagCommandService)}.{nameof(Create)}(creationRequest)",
                };
            }
        }

        static string _getParentKey(IFlagManager flagManager, Guid? parentId)
        {
            if (parentId is null)
            {
                return string.Empty;
            }

            // todo - improve - projection
            Flag? parent = flagManager.Read(parentId.Value);
            if (parent == null)
            {
                throw new FlagParentNotFound
                {
                    Area = $"{nameof(FlagCommandService)}.{nameof(Create)}(creationRequest)",
                };
            }

            return parent.Key;
        }
    }

    public FlagResponse Update(Guid id, FlagUpdateRequest updateRequest)
    {
        using IServiceScope serviceScope = _serviceScopeFactory.CreateScope();
        IFlagManager flagManager = serviceScope.ServiceProvider.GetRequiredService<IFlagManager>();

        Flag updatedEntity = flagManager.Update(id, updateRequest);

        flagManager
            .SaveChangesOrThrow(
                inner =>
                    new FlagUpdateFailed(null, inner)
                    {
                        Area = $"{nameof(FlagCommandService)}.{nameof(Update)}(id, updateRequest)",
                    });

        return updatedEntity.ToContract();
    }

    public IEnumerable<FlagResponse> Delete(Guid id, Guid? concurrencyToken = null)
    {
        using IServiceScope serviceScope = _serviceScopeFactory.CreateScope();
        IFlagManager flagManager = serviceScope.ServiceProvider.GetRequiredService<IFlagManager>();

        IEnumerable<Flag> deletedEntities = flagManager.Delete(id, concurrencyToken);

        flagManager
            .SaveChangesOrThrow(
                inner =>
                    new FlagDeletionFailed(null, inner)
                    {
                        Area = $"{nameof(FlagCommandService)}.{nameof(Delete)}(id, concurrencyToken)",
                    });

        return deletedEntities.ToContracts();
    }

    public IEnumerable<FlagResponse> Purge(Guid id, Guid? concurrencyToken = null)
    {
        using IServiceScope serviceScope = _serviceScopeFactory.CreateScope();
        IFlagManager flagManager = serviceScope.ServiceProvider.GetRequiredService<IFlagManager>();

        IEnumerable<Flag> purgedEntity = flagManager.Purge(id, concurrencyToken);

        flagManager
            .SaveChangesOrThrow(
                inner =>
                    new FlagPurgeFailed(null, inner)
                    {
                        Area = $"{nameof(FlagCommandService)}.{nameof(Purge)}(id, concurrencyToken)",
                    });

        return purgedEntity.ToContracts();
    }

    public IEnumerable<FlagResponse> Restore(Guid id, Guid? concurrencyToken = null)
    {
        using IServiceScope serviceScope = _serviceScopeFactory.CreateScope();
        IFlagManager flagManager = serviceScope.ServiceProvider.GetRequiredService<IFlagManager>();

        IEnumerable<Flag> restoredEntities = flagManager.Restore(id, concurrencyToken);

        flagManager
            .SaveChangesOrThrow(
                inner =>
                    new FlagRestorationFailed(null, inner)
                    {
                        Area = $"{nameof(FlagCommandService)}.{nameof(Restore)}(id, concurrencyToken)",
                    });

        return restoredEntities.ToContracts();
    }

    public void Enable(Guid id)
    {
        using IServiceScope serviceScope = _serviceScopeFactory.CreateScope();
        IFlagManager flagManager = serviceScope.ServiceProvider.GetRequiredService<IFlagManager>();

        flagManager.Enable(id);
    }

    public void Enable(string key)
    {
        using IServiceScope serviceScope = _serviceScopeFactory.CreateScope();
        IFlagManager flagManager = serviceScope.ServiceProvider.GetRequiredService<IFlagManager>();

        flagManager.Enable(key);
    }

    public void Enable(string name, Guid? parentId)
    {
        using IServiceScope serviceScope = _serviceScopeFactory.CreateScope();
        IFlagManager flagManager = serviceScope.ServiceProvider.GetRequiredService<IFlagManager>();

        flagManager.Enable(name, parentId);
    }

    public void Disable(Guid id)
    {
        using IServiceScope serviceScope = _serviceScopeFactory.CreateScope();
        IFlagManager flagManager = serviceScope.ServiceProvider.GetRequiredService<IFlagManager>();

        flagManager.Disable(id);
    }

    public void Disable(string key)
    {
        using IServiceScope serviceScope = _serviceScopeFactory.CreateScope();
        IFlagManager flagManager = serviceScope.ServiceProvider.GetRequiredService<IFlagManager>();

        flagManager.Disable(key);
    }

    public void Disable(string name, Guid? parentId)
    {
        using IServiceScope serviceScope = _serviceScopeFactory.CreateScope();
        IFlagManager flagManager = serviceScope.ServiceProvider.GetRequiredService<IFlagManager>();

        flagManager.Disable(name, parentId);
    }

    public async Task<FlagResponse> CreateAsync(FlagCreationRequest creationRequest, CancellationToken cancellationToken = default)
    {
        using IServiceScope serviceScope = _serviceScopeFactory.CreateScope();
        IFlagManager flagManager = serviceScope.ServiceProvider.GetRequiredService<IFlagManager>();

        _validateFlagName();

        string parentKey = await _getParentKeyAsync(creationRequest.ParentId);

        if (await flagManager.ExistsAsync(creationRequest.Name, creationRequest.ParentId, deleted: null, cancellationToken))
        {
            throw new FlagDuplicateFound { Area = $"{nameof(FlagCommandService)}.{nameof(CreateAsync)}(creationRequest)", };
        }

        Flag createdEntity = await flagManager.CreateAsync(creationRequest.ToEntity(parentKey), cancellationToken);

        await
            flagManager
                .SaveChangesOrThrowAsync(
                    inner =>
                        new FlagCreationFailed(null, inner)
                        {
                            Area = $"{nameof(FlagCommandService)}.{nameof(CreateAsync)}(creationRequest)",
                        },
                    cancellationToken);

        return createdEntity.ToContract();

        void _validateFlagName()
        {
            string name = creationRequest.Name;
            if (Regex.IsMatch(name, "[. ]"))
            {
                throw new InvalidFlagName("Flag name may not have the following characters: dot(.), space(' ').")
                {
                    Area = $"{nameof(FlagCommandService)}.{nameof(CreateAsync)}(creationRequest)",
                };
            }
        }

        async Task<string> _getParentKeyAsync(Guid? parentId)
        {
            if (parentId is null)
            {
                return string.Empty;
            }

            // todo - improve - projection
            Flag? parent = await flagManager.ReadAsync(parentId.Value, cancellationToken: cancellationToken);
            if (parent == null)
            {
                throw new FlagParentNotFound
                {
                    Area = $"{nameof(FlagCommandService)}.{nameof(CreateAsync)}(creationRequest)",
                };
            }

            return parent.Key;
        }
    }

    public async Task<FlagResponse> UpdateAsync(
        Guid id,
        FlagUpdateRequest updateRequest,
        CancellationToken cancellationToken = default)
    {
        using IServiceScope serviceScope = _serviceScopeFactory.CreateScope();
        IFlagManager flagManager = serviceScope.ServiceProvider.GetRequiredService<IFlagManager>();

        Flag updatedEntity = await flagManager.UpdateAsync(id, updateRequest, cancellationToken);

        await
            flagManager
                .SaveChangesOrThrowAsync(
                    inner =>
                        new FlagUpdateFailed(null, inner)
                        {
                            Area = $"{nameof(FlagCommandService)}.{nameof(UpdateAsync)}(id, updateRequest)",
                        },
                    cancellationToken);

        return updatedEntity.ToContract();
    }

    public async Task<IEnumerable<FlagResponse>> DeleteAsync(
        Guid id,
        Guid? concurrencyToken = null,
        CancellationToken cancellationToken = default)
    {
        using IServiceScope serviceScope = _serviceScopeFactory.CreateScope();
        IFlagManager flagManager = serviceScope.ServiceProvider.GetRequiredService<IFlagManager>();

        IEnumerable<Flag> deletedEntities = await flagManager.DeleteAsync(id, concurrencyToken, cancellationToken);

        await
            flagManager
                .SaveChangesOrThrowAsync(
                    inner =>
                        new FlagDeletionFailed(null, inner)
                        {
                            Area = $"{nameof(FlagCommandService)}.{nameof(DeleteAsync)}(id, concurrencyToken)",
                        },
                    cancellationToken);

        return deletedEntities.ToContracts();
    }

    public async Task<IEnumerable<FlagResponse>> PurgeAsync(
        Guid id,
        Guid? concurrencyToken = null,
        CancellationToken cancellationToken = default)
    {
        using IServiceScope serviceScope = _serviceScopeFactory.CreateScope();
        IFlagManager flagManager = serviceScope.ServiceProvider.GetRequiredService<IFlagManager>();

        IEnumerable<Flag> purgedEntities = await flagManager.PurgeAsync(id, concurrencyToken, cancellationToken);

        await
            flagManager
                .SaveChangesOrThrowAsync(
                    inner =>
                        new FlagPurgeFailed(null, inner)
                        {
                            Area = $"{nameof(FlagCommandService)}.{nameof(PurgeAsync)}(id, concurrencyToken)",
                        },
                    cancellationToken);

        return purgedEntities.ToContracts();
    }

    public async Task<IEnumerable<FlagResponse>> RestoreAsync(
        Guid id,
        Guid? concurrencyToken = null,
        CancellationToken cancellationToken = default)
    {
        using IServiceScope serviceScope = _serviceScopeFactory.CreateScope();
        IFlagManager flagManager = serviceScope.ServiceProvider.GetRequiredService<IFlagManager>();

        IEnumerable<Flag> restoredEntities = await flagManager.RestoreAsync(id, concurrencyToken, cancellationToken);

        await
            flagManager
                .SaveChangesOrThrowAsync(
                    inner =>
                        new FlagRestorationFailed(null, inner)
                        {
                            Area = $"{nameof(FlagCommandService)}.{nameof(RestoreAsync)}(id, concurrencyToken)",
                        },
                    cancellationToken);

        return restoredEntities.ToContracts();
    }

    public async Task EnableAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using IServiceScope serviceScope = _serviceScopeFactory.CreateScope();
        IFlagManager flagManager = serviceScope.ServiceProvider.GetRequiredService<IFlagManager>();

        await flagManager.EnableAsync(id, cancellationToken);
    }

    public async Task EnableAsync(string key, CancellationToken cancellationToken = default)
    {
        using IServiceScope serviceScope = _serviceScopeFactory.CreateScope();
        IFlagManager flagManager = serviceScope.ServiceProvider.GetRequiredService<IFlagManager>();

        await flagManager.EnableAsync(key, cancellationToken);
    }

    public async Task EnableAsync(
        string name,
        Guid? parentId,
        CancellationToken cancellationToken = default)
    {
        using IServiceScope serviceScope = _serviceScopeFactory.CreateScope();
        IFlagManager flagManager = serviceScope.ServiceProvider.GetRequiredService<IFlagManager>();

        await flagManager.EnableAsync(name, parentId, cancellationToken);
    }

    public async Task DisableAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using IServiceScope serviceScope = _serviceScopeFactory.CreateScope();
        IFlagManager flagManager = serviceScope.ServiceProvider.GetRequiredService<IFlagManager>();

        await flagManager.DisableAsync(id, cancellationToken);
    }

    public async Task DisableAsync(string key, CancellationToken cancellationToken = default)
    {
        using IServiceScope serviceScope = _serviceScopeFactory.CreateScope();
        IFlagManager flagManager = serviceScope.ServiceProvider.GetRequiredService<IFlagManager>();

        await flagManager.DisableAsync(key, cancellationToken);
    }

    public async Task DisableAsync(
        string name,
        Guid? parentId,
        CancellationToken cancellationToken = default)
    {
        using IServiceScope serviceScope = _serviceScopeFactory.CreateScope();
        IFlagManager flagManager = serviceScope.ServiceProvider.GetRequiredService<IFlagManager>();

        await flagManager.DisableAsync(name, parentId, cancellationToken);
    }
}
