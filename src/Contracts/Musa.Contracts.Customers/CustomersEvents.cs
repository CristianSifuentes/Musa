namespace Musa.Contracts.Customers;

// Eventos de integración del contexto Customers (anexo de contratos). Exchange «musa.customers», clave «<Name>.v<Version>».
// Llevan los datos personales de SQLDeep que Sales necesita para su copia (D4); nunca tarjetas (D13).

public record CustomerTypeCreated(int CustomerTypeId, string Name, string? Description);
public record CustomerTypeUpdated(int CustomerTypeId, string Name, string? Description);
/// <summary>D28: un tipo no se borra; se retira y se puede reactivar.</summary>
public record CustomerTypeRetired(int CustomerTypeId);
public record CustomerTypeReactivated(int CustomerTypeId);

public record CustomerRegistered(int CustomerId, string FirstName, string LastName, string Email, string? Phone, int CountryId,
    string City, int CustomerTypeId, DateOnly RegisteredOn, bool IsActive);

public record CustomerUpdated(int CustomerId, string FirstName, string LastName, string Email, string? Phone, int CountryId,
    string City, int CustomerTypeId, DateOnly RegisteredOn, bool IsActive);
