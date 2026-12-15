DECLARE @Email nvarchar(256) = N'editor@test.com';
DECLARE @RoleName nvarchar(256) = N'Editor';

IF @RoleName NOT IN (N'Editor', N'Admin')
    THROW 50000, 'Only Editor or Admin can be assigned with this script.', 1;

DECLARE @UserId nvarchar(450);
DECLARE @RoleId nvarchar(450);

SELECT @UserId = Id
FROM dbo.AspNetUsers
WHERE NormalizedEmail = UPPER(@Email);

IF @UserId IS NULL
    THROW 50001, 'Register this account before assigning a role.', 1;

SELECT @RoleId = Id
FROM dbo.AspNetRoles
WHERE NormalizedName = UPPER(@RoleName);

IF @RoleId IS NULL
    THROW 50002, 'The requested role does not exist.', 1;

IF NOT EXISTS (
    SELECT 1
    FROM dbo.AspNetUserRoles
    WHERE UserId = @UserId AND RoleId = @RoleId
)
BEGIN
    INSERT INTO dbo.AspNetUserRoles (UserId, RoleId)
    VALUES (@UserId, @RoleId);
END;