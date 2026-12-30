-- ============================================
-- E-COMMERCE DATABASE - SQL SERVER
-- ============================================

CREATE DATABASE EcommerceDB;
GO
USE EcommerceDB;
GO

-- ============================================
-- 1. CATEGORIES TABLE
-- ============================================
CREATE TABLE Categories (
    CategoryId    INT IDENTITY(1,1) PRIMARY KEY,
    Name          NVARCHAR(100)     NOT NULL,
    Description   NVARCHAR(500)     NULL,
    ImageUrl      NVARCHAR(500)     NULL,
    IsActive      BIT               NOT NULL DEFAULT 1,
    CreatedAt     DATETIME2         NOT NULL DEFAULT GETDATE()
);

-- ============================================
-- 2. USERS TABLE (Extended Identity)
-- ============================================
CREATE TABLE Users (
    UserId        NVARCHAR(450)     PRIMARY KEY,
    FullName      NVARCHAR(100)     NOT NULL,
    Email         NVARCHAR(256)     NOT NULL UNIQUE,
    PasswordHash  NVARCHAR(MAX)     NOT NULL,
    PhoneNumber   NVARCHAR(20)      NULL,
    Role          NVARCHAR(20)      NOT NULL DEFAULT 'Customer', -- Admin / Customer
    IsActive      BIT               NOT NULL DEFAULT 1,
    CreatedAt     DATETIME2         NOT NULL DEFAULT GETDATE()
);

-- ============================================
-- 3. PRODUCTS TABLE
-- ============================================
CREATE TABLE Products (
    ProductId      INT IDENTITY(1,1) PRIMARY KEY,
    CategoryId     INT               NOT NULL,
    Name           NVARCHAR(200)     NOT NULL,
    Description    NVARCHAR(MAX)     NULL,
    Price          DECIMAL(10,2)     NOT NULL,
    DiscountPrice  DECIMAL(10,2)     NULL,
    Stock          INT               NOT NULL DEFAULT 0,
    ImageUrl       NVARCHAR(500)     NULL,
    Brand          NVARCHAR(100)     NULL,
    Rating         DECIMAL(3,2)      NOT NULL DEFAULT 0.00,
    IsActive       BIT               NOT NULL DEFAULT 1,
    CreatedAt      DATETIME2         NOT NULL DEFAULT GETDATE(),
    UpdatedAt      DATETIME2         NULL,

    CONSTRAINT FK_Products_Categories FOREIGN KEY (CategoryId)
        REFERENCES Categories(CategoryId)
);

-- ============================================
-- 4. CART TABLE
-- ============================================
CREATE TABLE Cart (
    CartId      INT IDENTITY(1,1) PRIMARY KEY,
    UserId      NVARCHAR(450)     NOT NULL UNIQUE,
    CreatedAt   DATETIME2         NOT NULL DEFAULT GETDATE(),
    UpdatedAt   DATETIME2         NULL,

    CONSTRAINT FK_Cart_Users FOREIGN KEY (UserId)
        REFERENCES Users(UserId)
);

-- ============================================
-- 5. CART ITEMS TABLE
-- ============================================
CREATE TABLE CartItems (
    CartItemId   INT IDENTITY(1,1) PRIMARY KEY,
    CartId       INT               NOT NULL,
    ProductId    INT               NOT NULL,
    Quantity     INT               NOT NULL DEFAULT 1,
    UnitPrice    DECIMAL(10,2)     NOT NULL,

    CONSTRAINT FK_CartItems_Cart     FOREIGN KEY (CartId)    REFERENCES Cart(CartId),
    CONSTRAINT FK_CartItems_Products FOREIGN KEY (ProductId) REFERENCES Products(ProductId)
);

-- ============================================
-- 6. ORDERS TABLE
-- ============================================
CREATE TABLE Orders (
    OrderId          INT IDENTITY(1,1) PRIMARY KEY,
    UserId           NVARCHAR(450)     NOT NULL,
    OrderDate        DATETIME2         NOT NULL DEFAULT GETDATE(),
    TotalAmount      DECIMAL(10,2)     NOT NULL,
    Status           NVARCHAR(50)      NOT NULL DEFAULT 'Pending',
    -- Status values: Pending | Processing | Shipped | Delivered | Cancelled
    ShippingAddress  NVARCHAR(500)     NOT NULL,
    PaymentMethod    NVARCHAR(50)      NOT NULL,
    -- PaymentMethod: COD | UPI | Card | NetBanking
    PaymentStatus    NVARCHAR(50)      NOT NULL DEFAULT 'Unpaid',
    -- PaymentStatus: Unpaid | Paid | Refunded
    Notes            NVARCHAR(500)     NULL,

    CONSTRAINT FK_Orders_Users FOREIGN KEY (UserId)
        REFERENCES Users(UserId)
);

-- ============================================
-- 7. ORDER ITEMS TABLE
-- ============================================
CREATE TABLE OrderItems (
    OrderItemId  INT IDENTITY(1,1) PRIMARY KEY,
    OrderId      INT               NOT NULL,
    ProductId    INT               NOT NULL,
    Quantity     INT               NOT NULL,
    UnitPrice    DECIMAL(10,2)     NOT NULL,
    Subtotal     AS (Quantity * UnitPrice) PERSISTED,

    CONSTRAINT FK_OrderItems_Orders   FOREIGN KEY (OrderId)   REFERENCES Orders(OrderId),
    CONSTRAINT FK_OrderItems_Products FOREIGN KEY (ProductId) REFERENCES Products(ProductId)
);

-- ============================================
-- 8. PAYMENTS TABLE (Razorpay)
-- ============================================
CREATE TABLE Payments (
    PaymentId          INT IDENTITY(1,1) PRIMARY KEY,
    OrderId            INT               NOT NULL,
    UserId             NVARCHAR(450)     NOT NULL,
    RazorpayOrderId    NVARCHAR(100)     NOT NULL,   -- from Razorpay API
    RazorpayPaymentId  NVARCHAR(100)     NULL,        -- after success
    RazorpaySignature  NVARCHAR(300)     NULL,        -- for verification
    Amount             DECIMAL(10,2)     NOT NULL,
    Currency           NVARCHAR(10)      NOT NULL DEFAULT 'INR',
    Method             NVARCHAR(50)      NULL,
    -- Method: upi | card | netbanking
    Status             NVARCHAR(50)      NOT NULL DEFAULT 'Created',
    -- Status: Created | Authorized | Captured | Failed | Refunded
    PaidAt             DATETIME2         NULL,
    CreatedAt          DATETIME2         NOT NULL DEFAULT GETDATE(),

    CONSTRAINT FK_Payments_Orders FOREIGN KEY (OrderId) REFERENCES Orders(OrderId),
    CONSTRAINT FK_Payments_Users  FOREIGN KEY (UserId)  REFERENCES Users(UserId)
);

-- ============================================
-- 9. REVIEWS TABLE
-- ============================================
CREATE TABLE Reviews (
    ReviewId    INT IDENTITY(1,1) PRIMARY KEY,
    ProductId   INT               NOT NULL,
    UserId      NVARCHAR(450)     NOT NULL,
    Rating      INT               NOT NULL CHECK (Rating BETWEEN 1 AND 5),
    Comment     NVARCHAR(1000)    NULL,
    CreatedAt   DATETIME2         NOT NULL DEFAULT GETDATE(),

    CONSTRAINT FK_Reviews_Products FOREIGN KEY (ProductId) REFERENCES Products(ProductId),
    CONSTRAINT FK_Reviews_Users    FOREIGN KEY (UserId)    REFERENCES Users(UserId)
);

-- ============================================
-- 10. ADDRESSES TABLE (Multiple per user)
-- ============================================
CREATE TABLE Addresses (
    AddressId    INT IDENTITY(1,1) PRIMARY KEY,
    UserId       NVARCHAR(450)     NOT NULL,
    FullName     NVARCHAR(100)     NOT NULL,
    PhoneNumber  NVARCHAR(20)      NOT NULL,
    AddressLine1 NVARCHAR(200)     NOT NULL,
    AddressLine2 NVARCHAR(200)     NULL,
    City         NVARCHAR(100)     NOT NULL,
    State        NVARCHAR(100)     NOT NULL,
    PinCode      NVARCHAR(10)      NOT NULL,
    IsDefault    BIT               NOT NULL DEFAULT 0,

    CONSTRAINT FK_Addresses_Users FOREIGN KEY (UserId) REFERENCES Users(UserId)
);

-- ============================================
-- SAMPLE SEED DATA
-- ============================================

-- Categories
INSERT INTO Categories (Name, Description, ImageUrl) VALUES
('Electronics',   'Mobiles, Laptops, Gadgets', 'https://images.unsplash.com/photo-1498049794561-7780e7231661?w=500&auto=format&fit=crop&q=80'),
('Clothing',      'Men, Women, Kids Fashion', 'https://images.unsplash.com/photo-1489987707025-afc232f7ea0f?w=500&auto=format&fit=crop&q=80'),
('Home & Kitchen','Furniture, Appliances', 'https://images.unsplash.com/photo-1556911220-e15b29be8c8f?w=500&auto=format&fit=crop&q=80'),
('Books',         'Academic, Fiction, Non-Fiction', 'https://images.unsplash.com/photo-1497633762265-9d179a990aa6?w=500&auto=format&fit=crop&q=80'),
('Sports',        'Fitness, Outdoor, Equipment', 'https://images.unsplash.com/photo-1461896836934-ffe607ba8211?w=500&auto=format&fit=crop&q=80');

-- Admin User (Password should be hashed in real app)
INSERT INTO Users (UserId, FullName, Email, PasswordHash, Role) VALUES
('admin-001', 'Admin User', 'admin@shop.com', 'HASHED_PASSWORD', 'Admin');

-- Sample Products
INSERT INTO Products (CategoryId, Name, Price, DiscountPrice, Stock, Brand, ImageUrl) VALUES
(1, 'Samsung Galaxy S24',    65000.00, 60000.00, 50, 'Samsung',       'https://images.unsplash.com/photo-1610945265064-0e34e5519bbf?w=600&auto=format&fit=crop&q=80'),
(1, 'Apple iPhone 15',       89000.00, 85000.00, 30, 'Apple',         'https://images.unsplash.com/photo-1510557880182-3d4d3cba35a5?w=600&auto=format&fit=crop&q=80'),
(2, 'Men Cotton T-Shirt',      499.00,   399.00, 200, 'Roadster',      'https://images.unsplash.com/photo-1521572267360-ee0c2909d518?w=600&auto=format&fit=crop&q=80'),
(3, 'Wooden Study Table',    8500.00,  7500.00,  15, 'Wakefit',       'https://images.unsplash.com/photo-1518455027359-f3f8164ba6bd?w=600&auto=format&fit=crop&q=80'),
(4, 'Clean Code Book',        599.00,   499.00, 100, 'Robert Martin', 'https://images.unsplash.com/photo-1532012197267-da84d127e765?w=600&auto=format&fit=crop&q=80');

-- ============================================
-- 11. COUPONS TABLE
-- ============================================
CREATE TABLE Coupons (
    CouponId        INT IDENTITY(1,1) PRIMARY KEY,
    Code            NVARCHAR(50)      NOT NULL UNIQUE,
    Description     NVARCHAR(200)     NULL,
    DiscountType    NVARCHAR(20)      NOT NULL,
    -- DiscountType: Percentage | Fixed
    DiscountValue   DECIMAL(10,2)     NOT NULL,
    MinOrderAmount  DECIMAL(10,2)     NOT NULL DEFAULT 0,
    MaxDiscount     DECIMAL(10,2)     NULL,       -- max cap for percentage discount
    UsageLimit      INT               NOT NULL DEFAULT 1,
    UsedCount       INT               NOT NULL DEFAULT 0,
    IsActive        BIT               NOT NULL DEFAULT 1,
    ExpiryDate      DATETIME2         NOT NULL,
    CreatedAt       DATETIME2         NOT NULL DEFAULT GETDATE()
);

-- ============================================
-- 12. COUPON USAGE TABLE (track who used what)
-- ============================================
CREATE TABLE CouponUsage (
    CouponUsageId  INT IDENTITY(1,1) PRIMARY KEY,
    CouponId       INT               NOT NULL,
    UserId         NVARCHAR(450)     NOT NULL,
    OrderId        INT               NOT NULL,
    DiscountAmount DECIMAL(10,2)     NOT NULL,
    UsedAt         DATETIME2         NOT NULL DEFAULT GETDATE(),

    CONSTRAINT FK_CouponUsage_Coupons FOREIGN KEY (CouponId) REFERENCES Coupons(CouponId),
    CONSTRAINT FK_CouponUsage_Users   FOREIGN KEY (UserId)   REFERENCES Users(UserId),
    CONSTRAINT FK_CouponUsage_Orders  FOREIGN KEY (OrderId)  REFERENCES Orders(OrderId)
);

-- ============================================
-- 13. WISHLISTS TABLE
-- ============================================
CREATE TABLE Wishlists (
    WishlistId  INT IDENTITY(1,1) PRIMARY KEY,
    UserId      NVARCHAR(450)     NOT NULL,
    ProductId   INT               NOT NULL,
    AddedAt     DATETIME2         NOT NULL DEFAULT GETDATE(),

    CONSTRAINT FK_Wishlists_Users    FOREIGN KEY (UserId)    REFERENCES Users(UserId),
    CONSTRAINT FK_Wishlists_Products FOREIGN KEY (ProductId) REFERENCES Products(ProductId),
    CONSTRAINT UQ_Wishlist UNIQUE (UserId, ProductId)   -- prevent duplicate wishlist entries
);

-- ============================================
-- 14. PRODUCT IMAGES TABLE
-- ============================================
CREATE TABLE ProductImages (
    ImageId     INT IDENTITY(1,1) PRIMARY KEY,
    ProductId   INT               NOT NULL,
    ImageUrl    NVARCHAR(500)     NOT NULL,
    AltText     NVARCHAR(200)     NULL,
    IsMain      BIT               NOT NULL DEFAULT 0,  -- main display image
    SortOrder   INT               NOT NULL DEFAULT 0,  -- display order
    CreatedAt   DATETIME2         NOT NULL DEFAULT GETDATE(),

    CONSTRAINT FK_ProductImages_Products FOREIGN KEY (ProductId) REFERENCES Products(ProductId)
);

-- ============================================
-- 15. NOTIFICATIONS TABLE
-- ============================================
CREATE TABLE Notifications (
    NotificationId  INT IDENTITY(1,1) PRIMARY KEY,
    UserId          NVARCHAR(450)     NOT NULL,
    Title           NVARCHAR(200)     NOT NULL,
    Message         NVARCHAR(500)     NOT NULL,
    Type            NVARCHAR(50)      NOT NULL,
    -- Type: OrderPlaced | OrderShipped | OrderDelivered | PaymentFailed | Refund | Offer
    IsRead          BIT               NOT NULL DEFAULT 0,
    RedirectUrl     NVARCHAR(300)     NULL,   -- e.g. /orders/123
    CreatedAt       DATETIME2         NOT NULL DEFAULT GETDATE(),

    CONSTRAINT FK_Notifications_Users FOREIGN KEY (UserId) REFERENCES Users(UserId)
);

-- ============================================
-- 16. RETURNS TABLE
-- ============================================
CREATE TABLE Returns (
    ReturnId        INT IDENTITY(1,1) PRIMARY KEY,
    OrderId         INT               NOT NULL,
    UserId          NVARCHAR(450)     NOT NULL,
    Reason          NVARCHAR(500)     NOT NULL,
    Status          NVARCHAR(50)      NOT NULL DEFAULT 'Requested',
    -- Status: Requested | Approved | Rejected | Picked | Refunded
    ReturnType      NVARCHAR(50)      NOT NULL DEFAULT 'Refund',
    -- ReturnType: Refund | Replacement
    RequestedAt     DATETIME2         NOT NULL DEFAULT GETDATE(),
    ResolvedAt      DATETIME2         NULL,
    AdminNote       NVARCHAR(500)     NULL,

    CONSTRAINT FK_Returns_Orders FOREIGN KEY (OrderId) REFERENCES Orders(OrderId),
    CONSTRAINT FK_Returns_Users  FOREIGN KEY (UserId)  REFERENCES Users(UserId)
);

-- ============================================
-- 17. REFUNDS TABLE
-- ============================================
CREATE TABLE Refunds (
    RefundId            INT IDENTITY(1,1) PRIMARY KEY,
    ReturnId            INT               NOT NULL,
    PaymentId           INT               NOT NULL,
    RazorpayRefundId    NVARCHAR(100)     NULL,   -- from Razorpay refund API
    Amount              DECIMAL(10,2)     NOT NULL,
    Status              NVARCHAR(50)      NOT NULL DEFAULT 'Pending',
    -- Status: Pending | Processed | Failed
    RefundedAt          DATETIME2         NULL,
    CreatedAt           DATETIME2         NOT NULL DEFAULT GETDATE(),

    CONSTRAINT FK_Refunds_Returns  FOREIGN KEY (ReturnId)  REFERENCES Returns(ReturnId),
    CONSTRAINT FK_Refunds_Payments FOREIGN KEY (PaymentId) REFERENCES Payments(PaymentId)
);

-- ============================================
-- SAMPLE SEED DATA FOR NEW TABLES
-- ============================================

-- Coupons
INSERT INTO Coupons (Code, Description, DiscountType, DiscountValue, MinOrderAmount, MaxDiscount, UsageLimit, ExpiryDate) VALUES
('WELCOME10',  '10% off on first order',    'Percentage', 10.00,  500.00,  200.00, 1,   '2025-12-31'),
('FLAT100',    'Rs.100 off on Rs.999+',      'Fixed',     100.00,  999.00,    NULL, 100, '2025-12-31'),
('SAVE20',     '20% off max Rs.500',         'Percentage', 20.00, 1000.00,  500.00, 50,  '2025-06-30'),
('FREEDEL',    'Free delivery coupon',       'Fixed',      50.00,  299.00,    NULL, 200, '2025-12-31');

-- Product Images (multiple per product)
INSERT INTO ProductImages (ProductId, ImageUrl, AltText, IsMain, SortOrder) VALUES
(1, 'https://images.unsplash.com/photo-1610945265064-0e34e5519bbf?w=600&auto=format&fit=crop&q=80',  'Samsung S24 Front',  1, 1),
(2, 'https://images.unsplash.com/photo-1510557880182-3d4d3cba35a5?w=600&auto=format&fit=crop&q=80',     'iPhone 15 Front',    1, 1),
(3, 'https://images.unsplash.com/photo-1521572267360-ee0c2909d518?w=600&auto=format&fit=crop&q=80',  'Men Cotton T-Shirt', 1, 1),
(4, 'https://images.unsplash.com/photo-1518455027359-f3f8164ba6bd?w=600&auto=format&fit=crop&q=80',  'Wooden Study Table', 1, 1),
(5, 'https://images.unsplash.com/photo-1532012197267-da84d127e765?w=600&auto=format&fit=crop&q=80',  'Clean Code Book',    1, 1);