using Ridgeline.Domain.Common;
using Ridgeline.Domain.Rules;
using Ridgeline.Domain.Users;

namespace Ridgeline.Domain.Quotes;

public sealed record ApprovalRoute(UserRole? RequiredRole, UserId? ApproverId, RuleId? RuleId, string Explanation);
