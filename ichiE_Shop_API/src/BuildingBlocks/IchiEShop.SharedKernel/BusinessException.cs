namespace IchiEShop.SharedKernel;

public class BusinessException : Exception
{
    public BusinessException(string message) : base(message) { }
}
