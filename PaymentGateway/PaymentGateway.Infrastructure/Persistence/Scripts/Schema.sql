CREATE TABLE IF NOT EXISTS Orders (
    Id UUID PRIMARY KEY,
    ExternalSoftwareId VARCHAR(255) NOT NULL,
    Amount DECIMAL(18, 2) NOT NULL,
    Currency VARCHAR(3) NOT NULL,
    PaymentStatus VARCHAR(50) NOT NULL,
    PaymentProvider VARCHAR(50) NOT NULL,
    ProviderTransactionId VARCHAR(255),
    CreatedAt TIMESTAMP NOT NULL,
    ErrorMessage TEXT
);

CREATE UNIQUE INDEX IF NOT EXISTS idx_orders_provider_transaction_id ON Orders(ProviderTransactionId) WHERE ProviderTransactionId IS NOT NULL;

-- Procedure to Insert Order
CREATE OR REPLACE PROCEDURE sp_InsertOrder(
    p_Id UUID,
    p_ExternalSoftwareId VARCHAR,
    p_Amount DECIMAL,
    p_Currency VARCHAR,
    p_PaymentStatus VARCHAR,
    p_PaymentProvider VARCHAR,
    p_CreatedAt TIMESTAMP
)
LANGUAGE plpgsql
AS $$
BEGIN
    INSERT INTO Orders (Id, ExternalSoftwareId, Amount, Currency, PaymentStatus, PaymentProvider, CreatedAt)
    VALUES (p_Id, p_ExternalSoftwareId, p_Amount, p_Currency, p_PaymentStatus, p_PaymentProvider, p_CreatedAt);
END;
$$;

-- Procedure to Update Order
CREATE OR REPLACE PROCEDURE sp_UpdateOrder(
    p_Id UUID,
    p_PaymentStatus VARCHAR,
    p_ProviderTransactionId VARCHAR,
    p_ErrorMessage TEXT
)
LANGUAGE plpgsql
AS $$
BEGIN
    UPDATE Orders
    SET PaymentStatus = p_PaymentStatus,
        ProviderTransactionId = p_ProviderTransactionId,
        ErrorMessage = p_ErrorMessage
    WHERE Id = p_Id;
END;
$$;

-- Function to Get Order By Id (Since procedures don't return sets easily, we use functions for selects)
CREATE OR REPLACE FUNCTION fn_GetOrderById(p_Id UUID)
RETURNS SETOF Orders
LANGUAGE plpgsql
AS $$
BEGIN
    RETURN QUERY SELECT * FROM Orders WHERE Id = p_Id;
END;
$$;

-- Function to Get Order By ProviderTransactionId
CREATE OR REPLACE FUNCTION fn_GetOrderByProviderTransactionId(p_ProviderTransactionId VARCHAR)
RETURNS SETOF Orders
LANGUAGE plpgsql
AS $$
BEGIN
    RETURN QUERY SELECT * FROM Orders WHERE ProviderTransactionId = p_ProviderTransactionId;
END;
$$;
