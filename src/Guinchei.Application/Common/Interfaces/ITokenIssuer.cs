using Guinchei.Application.Common.Models;

namespace Guinchei.Application.Common.Interfaces;

public interface ITokenIssuer
{
    IssuedToken Generate(AuthenticatedUser user);
}
