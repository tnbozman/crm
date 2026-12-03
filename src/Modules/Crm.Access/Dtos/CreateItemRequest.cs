using System.ComponentModel.DataAnnotations;
using Crm.Access.Validation;

namespace Crm.Access.Dtos;

internal sealed record CreateItemRequest([Required, StringLength(ItemRules.NameMaxLength)] string Name);
