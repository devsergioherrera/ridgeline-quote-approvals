using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Ridgeline.Domain.Common;

namespace Ridgeline.Persistence.Converters;

public sealed class DraftIdConverter() : ValueConverter<DraftId, string>(id => id.Value, value => new DraftId(value));

public sealed class CustomerIdConverter() : ValueConverter<CustomerId, string>(id => id.Value, value => new CustomerId(value));

public sealed class PartNumberConverter() : ValueConverter<PartNumber, string>(id => id.Value, value => new PartNumber(value));

public sealed class UserIdConverter() : ValueConverter<UserId, string>(id => id.Value, value => new UserId(value));

public sealed class RuleIdConverter() : ValueConverter<RuleId, int>(id => id.Value, value => new RuleId(value));

/// <summary>SQLite cannot sort or compare DateTimeOffset, so times are stored as UTC.</summary>
public sealed class UtcConverter() : ValueConverter<DateTimeOffset, DateTime>(
    value => value.UtcDateTime, value => new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc)));
