namespace TuristickaAgencija.Services.Exceptions
{
    public class UserException : Exception
    {
        public UserException(string message) : base(message)
        {
        }
    }

    public class NotFoundException : UserException
    {
        public NotFoundException(string message) : base(message)
        {
        }
    }

    public class ForbiddenException : UserException
    {
        public ForbiddenException(string message) : base(message)
        {
        }
    }

    public class UnauthorizedException : UserException
    {
        public UnauthorizedException(string message) : base(message)
        {
        }
    }
}
