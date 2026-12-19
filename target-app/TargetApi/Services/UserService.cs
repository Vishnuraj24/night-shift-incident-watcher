namespace TargetApi.Services;

public interface IUserService
{
    object GetProfile(string? name);
}

public class UserService : IUserService
{
    public object GetProfile(string? name)
    {
        if (string.IsNullOrEmpty(name))
        {
            // Intentional NullReferenceException when user is missing
            string? missingUser = null;
            return missingUser!.ToString();
        }

        return new { Name = name, Profile = "Standard" };
    }
}
