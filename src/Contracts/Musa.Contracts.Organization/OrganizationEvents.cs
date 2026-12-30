namespace Musa.Contracts.Organization;

// Eventos de integración del contexto Organization (anexo de contratos). Exchange «musa.organization», clave «<Name>.v<Version>».

public record CountryCreated(int CountryId, string CountryCode, string Name, string Continent);
public record CountryUpdated(int CountryId, string CountryCode, string Name, string Continent);
/// <summary>D28: un país no se borra; se retira y se puede reactivar.</summary>
public record CountryRetired(int CountryId);
public record CountryReactivated(int CountryId);

public record BranchOpened(int BranchId, string Name, string City, int CountryId, string Address, bool IsActive);
public record BranchUpdated(int BranchId, string Name, string City, int CountryId, string Address, bool IsActive);

public record EmployeeHired(int EmployeeId, string FirstName, string LastName, string Email, int BranchId, DateOnly HireDate,
    string JobTitle, bool IsActive);
public record EmployeeUpdated(int EmployeeId, string FirstName, string LastName, string Email, int BranchId, DateOnly HireDate,
    string JobTitle, bool IsActive);
