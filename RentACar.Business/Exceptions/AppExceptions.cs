namespace RentACar.Business.Exceptions
{
    public abstract class AppException : Exception
    {
        public string ResourceKey { get; }
        public object[] Args { get; }

        protected AppException(string resourceKey, params object[] args)
            : base(resourceKey)
        {
            ResourceKey = resourceKey;
            Args = args;
        }
    }

    public class BusinessRuleException : AppException
    {
        public BusinessRuleException(string resourceKey, params object[] args)
            : base(resourceKey, args) { }
    }

    public class VehicleNotAvailableException : BusinessRuleException
    {
        public VehicleNotAvailableException(string plate)
            : base("Err_VehicleNotAvailable", plate) { }
    }

    public class ValidationException : AppException
    {
        public ValidationException(string resourceKey, params object[] args)
            : base(resourceKey, args) { }
    }

    public class NotFoundException : AppException
    {
        public NotFoundException(string resourceKey, params object[] args)
            : base(resourceKey, args) { }
    }
}
