namespace DuAnWeb.Exceptions;

public class PaymentBlockedException(string message) : InvalidOperationException(message);
