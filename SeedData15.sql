-- ============================================
-- E-COMMERCE SEED DATA SCRIPT (15+ ROWS PER TABLE)
-- ============================================

USE EcommerceDB;
GO

-- Set required options for tables with computed persisted columns / indexes
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
GO

-- 1. DELETE EXISTING DATA IN REVERSE FOREIGN KEY ORDER
DELETE FROM Refunds;
DELETE FROM Returns;
DELETE FROM CouponUsage;
DELETE FROM Wishlists;
DELETE FROM ProductImages;
DELETE FROM Notifications;
DELETE FROM Reviews;
DELETE FROM Payments;
DELETE FROM OrderItems;
DELETE FROM Orders;
DELETE FROM CartItems;
DELETE FROM Cart;
DELETE FROM Addresses;
DELETE FROM Products;
DELETE FROM Categories;
DELETE FROM Coupons;
DELETE FROM Users;
GO

-- 2. SEED USERS (1 Admin + 15 Customers)
-- Password hash for all customers is BCrypt hash of 'Password@123':
-- '$2a$11$e09Z9/d7.L21Wk45eA4k/uqB.n7wG7V3yqfK2PeeYwHjU9K28aOJe'
INSERT INTO Users (UserId, FullName, Email, PasswordHash, Role, IsActive, CreatedAt) VALUES
('admin-001', 'Admin User', 'admin@shop.com', 'HASHED_PASSWORD', 'Admin', 1, GETDATE()),
('user-001', 'Amit Sharma', 'amit@gmail.com', '$2a$11$e09Z9/d7.L21Wk45eA4k/uqB.n7wG7V3yqfK2PeeYwHjU9K28aOJe', 'Customer', 1, GETDATE()),
('user-002', 'Priya Patel', 'priya@gmail.com', '$2a$11$e09Z9/d7.L21Wk45eA4k/uqB.n7wG7V3yqfK2PeeYwHjU9K28aOJe', 'Customer', 1, GETDATE()),
('user-003', 'Rohan Das', 'rohan@gmail.com', '$2a$11$e09Z9/d7.L21Wk45eA4k/uqB.n7wG7V3yqfK2PeeYwHjU9K28aOJe', 'Customer', 1, GETDATE()),
('user-004', 'Sneha Reddy', 'sneha@gmail.com', '$2a$11$e09Z9/d7.L21Wk45eA4k/uqB.n7wG7V3yqfK2PeeYwHjU9K28aOJe', 'Customer', 1, GETDATE()),
('user-005', 'Vikram Singh', 'vikram@gmail.com', '$2a$11$e09Z9/d7.L21Wk45eA4k/uqB.n7wG7V3yqfK2PeeYwHjU9K28aOJe', 'Customer', 1, GETDATE()),
('user-006', 'Anjali Gupta', 'anjali@gmail.com', '$2a$11$e09Z9/d7.L21Wk45eA4k/uqB.n7wG7V3yqfK2PeeYwHjU9K28aOJe', 'Customer', 1, GETDATE()),
('user-007', 'Rahul Verma', 'rahul@gmail.com', '$2a$11$e09Z9/d7.L21Wk45eA4k/uqB.n7wG7V3yqfK2PeeYwHjU9K28aOJe', 'Customer', 1, GETDATE()),
('user-008', 'Karan Johar', 'karan@gmail.com', '$2a$11$e09Z9/d7.L21Wk45eA4k/uqB.n7wG7V3yqfK2PeeYwHjU9K28aOJe', 'Customer', 1, GETDATE()),
('user-009', 'Neha Kakkar', 'neha@gmail.com', '$2a$11$e09Z9/d7.L21Wk45eA4k/uqB.n7wG7V3yqfK2PeeYwHjU9K28aOJe', 'Customer', 1, GETDATE()),
('user-010', 'Deepika P', 'deepika@gmail.com', '$2a$11$e09Z9/d7.L21Wk45eA4k/uqB.n7wG7V3yqfK2PeeYwHjU9K28aOJe', 'Customer', 1, GETDATE()),
('user-011', 'Ranveer S', 'ranveer@gmail.com', '$2a$11$e09Z9/d7.L21Wk45eA4k/uqB.n7wG7V3yqfK2PeeYwHjU9K28aOJe', 'Customer', 1, GETDATE()),
('user-012', 'Alia Bhatt', 'alia@gmail.com', '$2a$11$e09Z9/d7.L21Wk45eA4k/uqB.n7wG7V3yqfK2PeeYwHjU9K28aOJe', 'Customer', 1, GETDATE()),
('user-013', 'Ranbir K', 'ranbir@gmail.com', '$2a$11$e09Z9/d7.L21Wk45eA4k/uqB.n7wG7V3yqfK2PeeYwHjU9K28aOJe', 'Customer', 1, GETDATE()),
('user-014', 'Katrina Kaif', 'katrina@gmail.com', '$2a$11$e09Z9/d7.L21Wk45eA4k/uqB.n7wG7V3yqfK2PeeYwHjU9K28aOJe', 'Customer', 1, GETDATE()),
('user-015', 'Vicky Kaushal', 'vicky@gmail.com', '$2a$11$e09Z9/d7.L21Wk45eA4k/uqB.n7wG7V3yqfK2PeeYwHjU9K28aOJe', 'Customer', 1, GETDATE());
GO

-- 3. SEED CATEGORIES (15 Categories)
SET IDENTITY_INSERT Categories ON;
INSERT INTO Categories (CategoryId, Name, Description, ImageUrl, IsActive, CreatedAt) VALUES
(1, 'Electronics', 'Mobiles, Laptops, Gadgets', 'https://images.unsplash.com/photo-1498049794561-7780e7231661?w=500&auto=format&fit=crop&q=80', 1, GETDATE()),
(2, 'Clothing', 'Men, Women, Kids Fashion', 'https://images.unsplash.com/photo-1489987707025-afc232f7ea0f?w=500&auto=format&fit=crop&q=80', 1, GETDATE()),
(3, 'Home & Kitchen', 'Furniture, Appliances', 'https://images.unsplash.com/photo-1556911220-e15b29be8c8f?w=500&auto=format&fit=crop&q=80', 1, GETDATE()),
(4, 'Books', 'Academic, Fiction, Non-Fiction', 'https://images.unsplash.com/photo-1497633762265-9d179a990aa6?w=500&auto=format&fit=crop&q=80', 1, GETDATE()),
(5, 'Sports', 'Fitness, Outdoor, Equipment', 'https://images.unsplash.com/photo-1461896836934-ffe607ba8211?w=500&auto=format&fit=crop&q=80', 1, GETDATE()),
(6, 'Beauty & Personal Care', 'Cosmetics, Skincare, Haircare', 'https://images.unsplash.com/photo-1596462502278-27bfdc403348?w=500&auto=format&fit=crop&q=80', 1, GETDATE()),
(7, 'Toys & Games', 'Kids toys, Board games', 'https://images.unsplash.com/photo-1539627831859-a911cf045aba?w=500&auto=format&fit=crop&q=80', 1, GETDATE()),
(8, 'Automotive', 'Car accessories, parts', 'https://images.unsplash.com/photo-1486006920555-c77dce18193b?w=500&auto=format&fit=crop&q=80', 1, GETDATE()),
(9, 'Groceries', 'Daily food essentials', 'https://images.unsplash.com/photo-1542838132-92c53300491e?w=500&auto=format&fit=crop&q=80', 1, GETDATE()),
(10, 'Health & Wellness', 'Vitamins, supplements', 'https://images.unsplash.com/photo-1584017911766-d451b3d0e843?w=500&auto=format&fit=crop&q=80', 1, GETDATE()),
(11, 'Jewelry & Watches', 'Premium accessories', 'https://images.unsplash.com/photo-1599643478518-a784e5dc4c8f?w=500&auto=format&fit=crop&q=80', 1, GETDATE()),
(12, 'Office Supplies', 'Stationery, desk organizers', 'https://images.unsplash.com/photo-1513151233558-d860c5398176?w=500&auto=format&fit=crop&q=80', 1, GETDATE()),
(13, 'Pet Supplies', 'Pet food, toys, beds', 'https://images.unsplash.com/photo-1583511655857-d19b40a7a54e?w=500&auto=format&fit=crop&q=80', 1, GETDATE()),
(14, 'Music & Instruments', 'Guitars, keyboards, audio', 'https://images.unsplash.com/photo-1511192336575-5a79af67a629?w=500&auto=format&fit=crop&q=80', 1, GETDATE()),
(15, 'Garden & Outdoor', 'Plants, garden tool sets', 'https://images.unsplash.com/photo-1416879595882-3373a0480b5b?w=500&auto=format&fit=crop&q=80', 1, GETDATE());
SET IDENTITY_INSERT Categories OFF;
GO

-- 4. SEED PRODUCTS (15 Products)
SET IDENTITY_INSERT Products ON;
INSERT INTO Products (ProductId, CategoryId, Name, Description, Price, DiscountPrice, Stock, ImageUrl, Brand, Rating, IsActive, CreatedAt) VALUES
(1, 1, 'Samsung Galaxy S24', 'Premium flagship mobile phone', 65000.00, 60000.00, 50, 'https://images.unsplash.com/photo-1610945265064-0e34e5519bbf?w=600&auto=format&fit=crop&q=80', 'Samsung', 4.50, 1, GETDATE()),
(2, 1, 'Apple iPhone 15', 'Latest smartphone from Apple', 89000.00, 85000.00, 30, 'https://images.unsplash.com/photo-1510557880182-3d4d3cba35a5?w=600&auto=format&fit=crop&q=80', 'Apple', 4.70, 1, GETDATE()),
(3, 2, 'Men Cotton T-Shirt', 'Comfortable 100% cotton crew neck shirt', 499.00, 399.00, 200, 'https://images.unsplash.com/photo-1521572267360-ee0c2909d518?w=600&auto=format&fit=crop&q=80', 'Roadster', 4.10, 1, GETDATE()),
(4, 3, 'Wooden Study Table', 'Sturdy wooden table for students and office works', 8500.00, 7500.00, 15, 'https://images.unsplash.com/photo-1518455027359-f3f8164ba6bd?w=600&auto=format&fit=crop&q=80', 'Wakefit', 4.30, 1, GETDATE()),
(5, 4, 'Clean Code Book', 'A handbook of agile software craftsmanship by Robert Martin', 599.00, 499.00, 100, 'https://images.unsplash.com/photo-1532012197267-da84d127e765?w=600&auto=format&fit=crop&q=80', 'Robert Martin', 4.80, 1, GETDATE()),
(6, 5, 'Anti-Slip Yoga Mat', '6mm eco-friendly cushioning yoga mat with carrying strap', 1200.00, 999.00, 80, 'https://images.unsplash.com/photo-1601925260368-ae2f83cf8b7f?w=600&auto=format&fit=crop&q=80', 'Boldfit', 4.20, 1, GETDATE()),
(7, 1, 'Sony WH-1000XM4 Headphones', 'Industry-leading noise canceling wireless headphones', 24999.00, 21999.00, 40, 'https://images.unsplash.com/photo-1505740420928-5e560c06d30e?w=600&auto=format&fit=crop&q=80', 'Sony', 4.80, 1, GETDATE()),
(8, 2, 'Women Summer Floral Dress', 'Breathable casual summer dress with floral pattern', 1499.00, 1199.00, 120, 'https://images.unsplash.com/photo-1572804013309-59a88b7e92f1?w=600&auto=format&fit=crop&q=80', 'Zara', 4.00, 1, GETDATE()),
(9, 3, 'Non-Stick Frying Pan', '24cm aluminum non-stick cooking pan with soft touch handle', 1800.00, 1499.00, 60, 'https://images.unsplash.com/photo-1584269600464-37b1b58a9fe7?w=600&auto=format&fit=crop&q=80', 'Prestige', 4.40, 1, GETDATE()),
(10, 4, 'The Hobbit Novel', 'Classic fantasy fiction book by J.R.R. Tolkien', 499.00, 399.00, 150, 'https://images.unsplash.com/photo-1629992101753-56d196c8aabb?w=600&auto=format&fit=crop&q=80', 'George Allen', 4.90, 1, GETDATE()),
(11, 2, 'Slim Fit Leather Wallet', 'Genuine leather bi-fold wallet for men with RFID block', 999.00, 799.00, 250, 'https://images.unsplash.com/photo-1627124765135-56551b3f945a?w=600&auto=format&fit=crop&q=80', 'Wildhorn', 4.30, 1, GETDATE()),
(12, 5, 'Adjustable Dumbbell Set', '20kg adjustable chrome dumbbell set with extension bar', 4500.00, 3999.00, 35, 'https://images.unsplash.com/photo-1638536532686-d610adfc8e5c?w=600&auto=format&fit=crop&q=80', 'Decathlon', 4.50, 1, GETDATE()),
(13, 3, 'Electric Kettle 1.5L', 'Stainless steel multi-purpose electric kettle with auto-off', 1599.00, 1199.00, 95, 'https://images.unsplash.com/photo-1576092768241-dec231879fc3?w=600&auto=format&fit=crop&q=80', 'Pigeon', 4.20, 1, GETDATE()),
(14, 3, 'Ergonomic Office Chair', 'High back mesh desk chair with adjustable lumbar support', 12000.00, 9999.00, 25, 'https://images.unsplash.com/photo-1505797149-43b0069ec26b?w=600&auto=format&fit=crop&q=80', 'Green Soul', 4.60, 1, GETDATE()),
(15, 1, 'Wireless Ergonomic Mouse', '2.4GHz optical silent click mouse with adjustable DPI', 899.00, 699.00, 180, 'https://images.unsplash.com/photo-1615663245857-ac93bb7c39e7?w=600&auto=format&fit=crop&q=80', 'Logitech', 4.40, 1, GETDATE());
SET IDENTITY_INSERT Products OFF;
GO

-- 5. SEED PRODUCT IMAGES (15 Records)
SET IDENTITY_INSERT ProductImages ON;
INSERT INTO ProductImages (ImageId, ProductId, ImageUrl, AltText, IsMain, SortOrder, CreatedAt) VALUES
(1, 1, 'https://images.unsplash.com/photo-1610945265064-0e34e5519bbf?w=600&auto=format&fit=crop&q=80', 'Samsung S24 Front', 1, 1, GETDATE()),
(2, 2, 'https://images.unsplash.com/photo-1510557880182-3d4d3cba35a5?w=600&auto=format&fit=crop&q=80', 'iPhone 15 Front', 1, 1, GETDATE()),
(3, 3, 'https://images.unsplash.com/photo-1521572267360-ee0c2909d518?w=600&auto=format&fit=crop&q=80', 'Men T-Shirt Crew', 1, 1, GETDATE()),
(4, 4, 'https://images.unsplash.com/photo-1518455027359-f3f8164ba6bd?w=600&auto=format&fit=crop&q=80', 'Wooden Study Table Set', 1, 1, GETDATE()),
(5, 5, 'https://images.unsplash.com/photo-1532012197267-da84d127e765?w=600&auto=format&fit=crop&q=80', 'Clean Code Book Hardcover', 1, 1, GETDATE()),
(6, 6, 'https://images.unsplash.com/photo-1601925260368-ae2f83cf8b7f?w=600&auto=format&fit=crop&q=80', 'Anti-Slip Yoga Mat', 1, 1, GETDATE()),
(7, 7, 'https://images.unsplash.com/photo-1505740420928-5e560c06d30e?w=600&auto=format&fit=crop&q=80', 'Sony Headphones Front', 1, 1, GETDATE()),
(8, 8, 'https://images.unsplash.com/photo-1572804013309-59a88b7e92f1?w=600&auto=format&fit=crop&q=80', 'Floral Dress Summer', 1, 1, GETDATE()),
(9, 9, 'https://images.unsplash.com/photo-1584269600464-37b1b58a9fe7?w=600&auto=format&fit=crop&q=80', 'Frying Pan Display', 1, 1, GETDATE()),
(10, 10, 'https://images.unsplash.com/photo-1629992101753-56d196c8aabb?w=600&auto=format&fit=crop&q=80', 'The Hobbit Tolkien Novel', 1, 1, GETDATE()),
(11, 11, 'https://images.unsplash.com/photo-1627124765135-56551b3f945a?w=600&auto=format&fit=crop&q=80', 'Brown Leather Wallet', 1, 1, GETDATE()),
(12, 12, 'https://images.unsplash.com/photo-1638536532686-d610adfc8e5c?w=600&auto=format&fit=crop&q=80', 'Chrome Dumbbell Pair', 1, 1, GETDATE()),
(13, 13, 'https://images.unsplash.com/photo-1576092768241-dec231879fc3?w=600&auto=format&fit=crop&q=80', 'Electric Kettle Boiling', 1, 1, GETDATE()),
(14, 14, 'https://images.unsplash.com/photo-1505797149-43b0069ec26b?w=600&auto=format&fit=crop&q=80', 'Ergonomic Office Chair Mesh', 1, 1, GETDATE()),
(15, 15, 'https://images.unsplash.com/photo-1615663245857-ac93bb7c39e7?w=600&auto=format&fit=crop&q=80', 'Logitech Wireless Mouse', 1, 1, GETDATE());
SET IDENTITY_INSERT ProductImages OFF;
GO

-- 6. SEED ADDRESSES (15 Addresses)
SET IDENTITY_INSERT Addresses ON;
INSERT INTO Addresses (AddressId, UserId, FullName, PhoneNumber, AddressLine1, AddressLine2, City, State, PinCode, IsDefault) VALUES
(1, 'user-001', 'Amit Sharma', '9876543210', 'Flat 402, Lotus Residency', 'Jayanagar 4th Block', 'Bangalore', 'Karnataka', '560041', 1),
(2, 'user-002', 'Priya Patel', '9876543211', '12, Shanti Kunj Society', 'Near Subhash Chowk', 'Ahmedabad', 'Gujarat', '380009', 1),
(3, 'user-003', 'Rohan Das', '9876543212', '7/1B, Salt Lake Sector 1', 'Near City Center', 'Kolkata', 'West Bengal', '700064', 1),
(4, 'user-004', 'Sneha Reddy', '9876543213', 'H.No 3-45, Jubilee Hills', 'Road No 36', 'Hyderabad', 'Telangana', '500033', 1),
(5, 'user-005', 'Vikram Singh', '9876543214', 'C-45, Malviya Nagar', 'Opposite Market Complex', 'Jaipur', 'Rajasthan', '302017', 1),
(6, 'user-006', 'Anjali Gupta', '9876543215', 'Sector 15, H.No 502', 'Near Metro Station', 'Noida', 'Uttar Pradesh', '201301', 1),
(7, 'user-007', 'Rahul Verma', '9876543216', 'Pocket B-5, Sector 8', 'Rohini', 'New Delhi', 'Delhi', '110085', 1),
(8, 'user-008', 'Karan Johar', '9876543217', 'Carter Road Res', 'Bandra West', 'Mumbai', 'Maharashtra', '400050', 1),
(9, 'user-009', 'Neha Kakkar', '9876543218', 'Versova Heights', 'Andheri West', 'Mumbai', 'Maharashtra', '400053', 1),
(10, 'user-010', 'Deepika Padukone', '9876543219', 'Prabhadevi Towers', 'Prabhadevi', 'Mumbai', 'Maharashtra', '400025', 1),
(11, 'user-011', 'Ranveer Singh', '9876543220', 'Bandra Apts', 'Bandra West', 'Mumbai', 'Maharashtra', '400050', 1),
(12, 'user-012', 'Alia Bhatt', '9876543221', 'Juhu Garden Society', 'Juhu', 'Mumbai', 'Maharashtra', '400049', 1),
(13, 'user-013', 'Ranbir Kapoor', '9876543222', 'Pali Hill Bungalow', 'Bandra', 'Mumbai', 'Maharashtra', '400050', 1),
(14, 'user-014', 'Katrina Kaif', '9876543223', 'Andheri Link Road', 'Lokhandwala', 'Mumbai', 'Maharashtra', '400058', 1),
(15, 'user-015', 'Vicky Kaushal', '9876543224', 'Prithvi Apartments', 'Juhu', 'Mumbai', 'Maharashtra', '400049', 1);
SET IDENTITY_INSERT Addresses OFF;
GO

-- 7. SEED COUPONS (15 Coupons)
SET IDENTITY_INSERT Coupons ON;
INSERT INTO Coupons (CouponId, Code, Description, DiscountType, DiscountValue, MinOrderAmount, MaxDiscount, UsageLimit, UsedCount, IsActive, ExpiryDate, CreatedAt) VALUES
(1, 'WELCOME10', '10% off on first order', 'Percentage', 10.00, 500.00, 200.00, 100, 15, 1, '2026-12-31', GETDATE()),
(2, 'FLAT100', 'Rs.100 off on Rs.999+', 'Fixed', 100.00, 999.00, NULL, 500, 8, 1, '2026-12-31', GETDATE()),
(3, 'SAVE20', '20% off max Rs.500', 'Percentage', 20.00, 1000.00, 500.00, 200, 4, 1, '2026-06-30', GETDATE()),
(4, 'FREEDEL', 'Free delivery coupon', 'Fixed', 50.00, 299.00, NULL, 1000, 12, 1, '2026-12-31', GETDATE()),
(5, 'DISCOUNT15', 'Flat 15% discount', 'Percentage', 15.00, 600.00, 300.00, 100, 0, 1, '2026-12-31', GETDATE()),
(6, 'FESTIVE25', 'Special 25% off festive deal', 'Percentage', 25.00, 2000.00, 1000.00, 50, 0, 1, '2026-12-31', GETDATE()),
(7, 'SUPER30', '30% off on premium items', 'Percentage', 30.00, 1500.00, 600.00, 150, 0, 1, '2026-12-31', GETDATE()),
(8, 'CASHBACK50', 'Flat Rs.50 off discount', 'Fixed', 50.00, 499.00, NULL, 300, 0, 1, '2026-12-31', GETDATE()),
(9, 'MEGA10', 'Megastore 10% discount', 'Percentage', 10.00, 1000.00, 500.00, 500, 0, 1, '2026-12-31', GETDATE()),
(10, 'OFFER5', 'Quick Flat Rs.5 off', 'Fixed', 5.00, 99.00, NULL, 1000, 0, 1, '2026-12-31', GETDATE()),
(11, 'PROMO12', '12% promotional discount', 'Percentage', 12.00, 800.00, 250.00, 200, 0, 1, '2026-12-31', GETDATE()),
(12, 'SPECIAL18', 'Special 18% store-wide off', 'Percentage', 18.00, 1200.00, 400.00, 100, 0, 1, '2026-12-31', GETDATE()),
(13, 'CLEANCODE', 'Developers 50% discount cap Rs.100', 'Percentage', 50.00, 300.00, 100.00, 500, 0, 1, '2026-12-31', GETDATE()),
(14, 'SPORTS20', '20% off on fitness gear', 'Percentage', 20.00, 900.00, 300.00, 100, 0, 1, '2026-12-31', GETDATE()),
(15, 'ELEC50', 'Flat Rs.50 off electronics', 'Fixed', 50.00, 999.00, NULL, 200, 0, 1, '2026-12-31', GETDATE());
SET IDENTITY_INSERT Coupons OFF;
GO

-- 8. SEED CARTS (15 Carts, 1 for each user)
SET IDENTITY_INSERT Cart ON;
INSERT INTO Cart (CartId, UserId, CreatedAt, UpdatedAt) VALUES
(1, 'user-001', GETDATE(), NULL),
(2, 'user-002', GETDATE(), NULL),
(3, 'user-003', GETDATE(), NULL),
(4, 'user-004', GETDATE(), NULL),
(5, 'user-005', GETDATE(), NULL),
(6, 'user-006', GETDATE(), NULL),
(7, 'user-007', GETDATE(), NULL),
(8, 'user-008', GETDATE(), NULL),
(9, 'user-009', GETDATE(), NULL),
(10, 'user-010', GETDATE(), NULL),
(11, 'user-011', GETDATE(), NULL),
(12, 'user-012', GETDATE(), NULL),
(13, 'user-013', GETDATE(), NULL),
(14, 'user-014', GETDATE(), NULL),
(15, 'user-015', GETDATE(), NULL);
SET IDENTITY_INSERT Cart OFF;
GO

-- 9. SEED CART ITEMS (15 Cart Items)
SET IDENTITY_INSERT CartItems ON;
INSERT INTO CartItems (CartItemId, CartId, ProductId, Quantity, UnitPrice) VALUES
(1, 1, 3, 2, 399.00),
(2, 1, 6, 1, 999.00),
(3, 2, 1, 1, 60000.00),
(4, 3, 10, 3, 399.00),
(5, 4, 15, 1, 699.00),
(6, 4, 3, 4, 399.00),
(7, 5, 5, 2, 499.00),
(8, 6, 9, 1, 1499.00),
(9, 7, 11, 2, 799.00),
(10, 8, 13, 1, 1199.00),
(11, 9, 7, 1, 21999.00),
(12, 10, 8, 2, 1199.00),
(13, 11, 12, 1, 3999.00),
(14, 12, 2, 1, 85000.00),
(15, 13, 15, 2, 699.00);
SET IDENTITY_INSERT CartItems OFF;
GO

-- 10. SEED ORDERS (15 Orders)
SET IDENTITY_INSERT Orders ON;
INSERT INTO Orders (OrderId, UserId, OrderDate, TotalAmount, Status, ShippingAddress, PaymentMethod, PaymentStatus, Notes) VALUES
(1, 'user-001', DATEADD(day, -10, GETDATE()), 399.00, 'Delivered', 'Flat 402, Lotus Residency, Bangalore, Karnataka, 560041', 'UPI', 'Paid', 'Deliver after 5 PM'),
(2, 'user-002', DATEADD(day, -9, GETDATE()), 60000.00, 'Delivered', '12, Shanti Kunj Society, Ahmedabad, Gujarat, 380009', 'Card', 'Paid', 'Handle with care'),
(3, 'user-003', DATEADD(day, -8, GETDATE()), 1197.00, 'Delivered', '7/1B, Salt Lake Sector 1, Kolkata, West Bengal, 700064', 'COD', 'Paid', ''),
(4, 'user-004', DATEADD(day, -7, GETDATE()), 2295.00, 'Delivered', 'H.No 3-45, Jubilee Hills, Hyderabad, Telangana, 500033', 'UPI', 'Paid', 'Gift wrap please'),
(5, 'user-005', DATEADD(day, -6, GETDATE()), 998.00, 'Delivered', 'C-45, Malviya Nagar, Jaipur, Rajasthan, 302017', 'COD', 'Paid', ''),
(6, 'user-006', DATEADD(day, -5, GETDATE()), 1499.00, 'Delivered', 'Sector 15, H.No 502, Noida, Uttar Pradesh, 201301', 'UPI', 'Paid', 'Ring bell on arrival'),
(7, 'user-007', DATEADD(day, -4, GETDATE()), 1598.00, 'Cancelled', 'Pocket B-5, Sector 8, New Delhi, Delhi, 110085', 'UPI', 'Refunded', 'Cancelled by customer'),
(8, 'user-008', DATEADD(day, -3, GETDATE()), 1199.00, 'Delivered', 'Carter Road Res, Mumbai, Maharashtra, 400050', 'NetBanking', 'Paid', ''),
(9, 'user-009', DATEADD(day, -2, GETDATE()), 21999.00, 'Shipped', 'Versova Heights, Mumbai, Maharashtra, 400053', 'UPI', 'Paid', ''),
(10, 'user-010', DATEADD(day, -1, GETDATE()), 2398.00, 'Processing', 'Prabhadevi Towers, Mumbai, Maharashtra, 400025', 'UPI', 'Paid', ''),
(11, 'user-011', GETDATE(), 3999.00, 'Pending', 'Bandra Apts, Mumbai, Maharashtra, 400050', 'COD', 'Unpaid', ''),
(12, 'user-012', GETDATE(), 85000.00, 'Pending', 'Juhu Garden Society, Mumbai, Maharashtra, 400049', 'UPI', 'Unpaid', 'Pending gateway payment'),
(13, 'user-013', GETDATE(), 1398.00, 'Pending', 'Pali Hill Bungalow, Mumbai, Maharashtra, 400050', 'COD', 'Unpaid', ''),
(14, 'user-014', GETDATE(), 999.00, 'Pending', 'Andheri Link Road, Mumbai, Maharashtra, 400058', 'COD', 'Unpaid', ''),
(15, 'user-015', GETDATE(), 21999.00, 'Pending', 'Prithvi Apartments, Mumbai, Maharashtra, 400049', 'Card', 'Unpaid', '');
SET IDENTITY_INSERT Orders OFF;
GO

-- 11. SEED ORDER ITEMS (15 Order Items)
SET IDENTITY_INSERT OrderItems ON;
INSERT INTO OrderItems (OrderItemId, OrderId, ProductId, Quantity, UnitPrice) VALUES
(1, 1, 3, 1, 399.00),
(2, 2, 1, 1, 60000.00),
(3, 3, 10, 3, 399.00),
(4, 4, 15, 1, 699.00),
(5, 4, 3, 4, 399.00),
(6, 5, 5, 2, 499.00),
(7, 6, 9, 1, 1499.00),
(8, 7, 11, 2, 799.00),
(9, 8, 13, 1, 1199.00),
(10, 9, 7, 1, 21999.00),
(11, 10, 8, 2, 1199.00),
(12, 11, 12, 1, 3999.00),
(13, 12, 2, 1, 85000.00),
(14, 13, 15, 2, 699.00),
(15, 14, 6, 1, 999.00);
SET IDENTITY_INSERT OrderItems OFF;
GO

-- 12. SEED PAYMENTS (15 Payments, matching the Orders)
SET IDENTITY_INSERT Payments ON;
INSERT INTO Payments (PaymentId, OrderId, UserId, RazorpayOrderId, RazorpayPaymentId, RazorpaySignature, Amount, Currency, Method, Status, PaidAt, CreatedAt) VALUES
(1, 1, 'user-001', 'order_m1', 'pay_m1', 'sig_m1', 399.00, 'INR', 'upi', 'Captured', DATEADD(day, -10, GETDATE()), DATEADD(day, -10, GETDATE())),
(2, 2, 'user-002', 'order_m2', 'pay_m2', 'sig_m2', 60000.00, 'INR', 'card', 'Captured', DATEADD(day, -9, GETDATE()), DATEADD(day, -9, GETDATE())),
(3, 3, 'user-003', 'order_m3', NULL, NULL, 1197.00, 'INR', 'cod', 'Captured', DATEADD(day, -8, GETDATE()), DATEADD(day, -8, GETDATE())),
(4, 4, 'user-004', 'order_m4', 'pay_m4', 'sig_m4', 2295.00, 'INR', 'upi', 'Captured', DATEADD(day, -7, GETDATE()), DATEADD(day, -7, GETDATE())),
(5, 5, 'user-005', 'order_m5', NULL, NULL, 998.00, 'INR', 'cod', 'Captured', DATEADD(day, -6, GETDATE()), DATEADD(day, -6, GETDATE())),
(6, 6, 'user-006', 'order_m6', 'pay_m6', 'sig_m6', 1499.00, 'INR', 'upi', 'Captured', DATEADD(day, -5, GETDATE()), DATEADD(day, -5, GETDATE())),
(7, 7, 'user-007', 'order_m7', 'pay_m7', 'sig_m7', 1598.00, 'INR', 'upi', 'Refunded', DATEADD(day, -4, GETDATE()), DATEADD(day, -4, GETDATE())),
(8, 8, 'user-008', 'order_m8', 'pay_m8', 'sig_m8', 1199.00, 'INR', 'netbanking', 'Captured', DATEADD(day, -3, GETDATE()), DATEADD(day, -3, GETDATE())),
(9, 9, 'user-009', 'order_m9', 'pay_m9', 'sig_m9', 21999.00, 'INR', 'upi', 'Captured', DATEADD(day, -2, GETDATE()), DATEADD(day, -2, GETDATE())),
(10, 10, 'user-010', 'order_m10', 'pay_m10', 'sig_m10', 2398.00, 'INR', 'upi', 'Captured', DATEADD(day, -1, GETDATE()), DATEADD(day, -1, GETDATE())),
(11, 11, 'user-011', 'order_m11', NULL, NULL, 3999.00, 'INR', NULL, 'Created', NULL, GETDATE()),
(12, 12, 'user-012', 'order_m12', NULL, NULL, 85000.00, 'INR', NULL, 'Created', NULL, GETDATE()),
(13, 13, 'user-013', 'order_m13', NULL, NULL, 1398.00, 'INR', NULL, 'Created', NULL, GETDATE()),
(14, 14, 'user-014', 'order_m14', NULL, NULL, 999.00, 'INR', NULL, 'Failed', NULL, GETDATE()),
(15, 15, 'user-015', 'order_m15', NULL, NULL, 21999.00, 'INR', NULL, 'Created', NULL, GETDATE());
SET IDENTITY_INSERT Payments OFF;
GO

-- 13. SEED REVIEWS (15 Reviews)
SET IDENTITY_INSERT Reviews ON;
INSERT INTO Reviews (ReviewId, ProductId, UserId, Rating, Comment, CreatedAt) VALUES
(1, 1, 'user-002', 5, 'Absolutely love the display and the camera. High battery life!', GETDATE()),
(2, 2, 'user-012', 5, 'iPhone 15 is just smooth. Dynamic island looks very helpful.', GETDATE()),
(3, 3, 'user-001', 4, 'Very good quality cotton. Fit is nice.', GETDATE()),
(4, 4, 'user-006', 4, 'Sturdy and holds weight well, but took a while to assemble.', GETDATE()),
(5, 5, 'user-005', 5, 'A must-read for all software developers. Changed the way I write code.', GETDATE()),
(6, 6, 'user-014', 4, 'Anti-slip grip is great. Soft cushioning.', GETDATE()),
(7, 7, 'user-009', 5, 'Noise cancellation is best in class. Extremely comfortable.', GETDATE()),
(8, 8, 'user-010', 4, 'Beautiful summer dress. Fits true to size.', GETDATE()),
(9, 9, 'user-006', 4, 'Requires very little oil. Smooth non-stick surface.', GETDATE()),
(10, 10, 'user-003', 5, 'Tolkien is a master storyteller. A wonderful fantasy novel!', GETDATE()),
(11, 11, 'user-007', 4, 'RFID protection works. Sleek design.', GETDATE()),
(12, 12, 'user-011', 5, 'Heavy duty weights. Sturdy bars.', GETDATE()),
(13, 13, 'user-008', 4, 'Boils water under 2 minutes. Safe auto shutoff.', GETDATE()),
(14, 14, 'user-015', 5, 'Incredible lumbar support. Completely fixed my back pain.', GETDATE()),
(15, 15, 'user-013', 4, 'Ergonomic shape. Silent clicks and fast scrolling.', GETDATE());
SET IDENTITY_INSERT Reviews OFF;
GO

-- 14. SEED COUPON USAGE (15 usages)
SET IDENTITY_INSERT CouponUsage ON;
INSERT INTO CouponUsage (CouponUsageId, CouponId, UserId, OrderId, DiscountAmount, UsedAt) VALUES
(1, 1, 'user-001', 1, 50.00, GETDATE()),
(2, 2, 'user-002', 2, 100.00, GETDATE()),
(3, 3, 'user-003', 3, 150.00, GETDATE()),
(4, 4, 'user-004', 4, 50.00, GETDATE()),
(5, 1, 'user-005', 5, 49.00, GETDATE()),
(6, 2, 'user-006', 6, 100.00, GETDATE()),
(7, 3, 'user-007', 7, 200.00, GETDATE()),
(8, 4, 'user-008', 8, 50.00, GETDATE()),
(9, 1, 'user-009', 9, 200.00, GETDATE()),
(10, 2, 'user-010', 10, 100.00, GETDATE()),
(11, 3, 'user-011', 11, 300.00, GETDATE()),
(12, 4, 'user-012', 12, 50.00, GETDATE()),
(13, 1, 'user-013', 13, 139.00, GETDATE()),
(14, 2, 'user-014', 14, 100.00, GETDATE()),
(15, 3, 'user-015', 15, 500.00, GETDATE());
SET IDENTITY_INSERT CouponUsage OFF;
GO

-- 15. SEED WISHLISTS (15 items)
SET IDENTITY_INSERT Wishlists ON;
INSERT INTO Wishlists (WishlistId, UserId, ProductId, AddedAt) VALUES
(1, 'user-001', 1, GETDATE()),
(2, 'user-001', 2, GETDATE()),
(3, 'user-002', 5, GETDATE()),
(4, 'user-003', 7, GETDATE()),
(5, 'user-004', 10, GETDATE()),
(6, 'user-005', 14, GETDATE()),
(7, 'user-006', 15, GETDATE()),
(8, 'user-007', 3, GETDATE()),
(9, 'user-008', 6, GETDATE()),
(10, 'user-009', 11, GETDATE()),
(11, 'user-010', 12, GETDATE()),
(12, 'user-011', 2, GETDATE()),
(13, 'user-012', 13, GETDATE()),
(14, 'user-013', 1, GETDATE()),
(15, 'user-014', 9, GETDATE());
SET IDENTITY_INSERT Wishlists OFF;
GO

-- 16. SEED NOTIFICATIONS (15 Notifications)
SET IDENTITY_INSERT Notifications ON;
INSERT INTO Notifications (NotificationId, UserId, Title, Message, Type, IsRead, RedirectUrl, CreatedAt) VALUES
(1, 'user-001', 'Order Placed', 'Your order #1 has been placed successfully.', 'OrderPlaced', 1, '/Order/Details/1', GETDATE()),
(2, 'user-002', 'Payment Confirmed', 'Payment received for order #2.', 'OrderPlaced', 1, '/Order/Details/2', GETDATE()),
(3, 'user-003', 'Order Delivered', 'Your order #3 has been delivered.', 'OrderDelivered', 0, '/Order/Details/3', GETDATE()),
(4, 'user-004', 'Refund Processed', 'Refund for return request has been processed.', 'Refund', 0, '/Order/Details/4', GETDATE()),
(5, 'user-005', 'Order Placed', 'Your order #5 is ready.', 'OrderPlaced', 1, '/Order/Details/5', GETDATE()),
(6, 'user-006', 'Offer of the Day', 'Get flat 20% off using code SAVE20 today!', 'Offer', 0, '/Home/Index', GETDATE()),
(7, 'user-007', 'Refund Approved', 'Your return for order #7 has been approved.', 'Refund', 1, '/Order/Details/7', GETDATE()),
(8, 'user-008', 'Order Shipped', 'Your order #8 is on the way.', 'OrderShipped', 0, '/Order/Details/8', GETDATE()),
(9, 'user-009', 'Payment Failed', 'Payment for order #9 failed. Retry payment.', 'PaymentFailed', 0, '/Order/Details/9', GETDATE()),
(10, 'user-010', 'Welcome to ShopSphere', 'Thank you for registering on ShopSphere.', 'Offer', 1, '/Home/Index', GETDATE()),
(11, 'user-011', 'Order Placed', 'Your order #11 is awaiting payment.', 'OrderPlaced', 0, '/Order/Details/11', GETDATE()),
(12, 'user-012', 'Payment Confirmed', 'Payment received for order #12.', 'OrderPlaced', 0, '/Order/Details/12', GETDATE()),
(13, 'user-013', 'Order Delivered', 'Your order #13 has been delivered.', 'OrderDelivered', 1, '/Order/Details/13', GETDATE()),
(14, 'user-014', 'Order Placed', 'Your order #14 has been placed.', 'OrderPlaced', 0, '/Order/Details/14', GETDATE()),
(15, 'user-015', 'Offer Alert', 'Welcome coupon WELCOME10 is active.', 'Offer', 0, '/Home/Index', GETDATE());
SET IDENTITY_INSERT Notifications OFF;
GO

-- 17. SEED RETURNS (15 Returns)
SET IDENTITY_INSERT Returns ON;
INSERT INTO Returns (ReturnId, OrderId, UserId, Reason, Status, ReturnType, RequestedAt, ResolvedAt, AdminNote) VALUES
(1, 1, 'user-001', 'Wrong size delivered', 'Refunded', 'Refund', DATEADD(day, -5, GETDATE()), DATEADD(day, -4, GETDATE()), 'Refund issued via Razorpay'),
(2, 2, 'user-002', 'Defective phone screen', 'Approved', 'Refund', DATEADD(day, -4, GETDATE()), DATEADD(day, -3, GETDATE()), 'Customer returning item'),
(3, 3, 'user-003', 'Quality not as expected', 'Rejected', 'Refund', DATEADD(day, -3, GETDATE()), DATEADD(day, -2, GETDATE()), 'Items worn and tags removed'),
(4, 4, 'user-004', 'Item damaged in transit', 'Requested', 'Refund', DATEADD(day, -2, GETDATE()), NULL, NULL),
(5, 5, 'user-005', 'Color mismatch', 'Requested', 'Refund', DATEADD(day, -1, GETDATE()), NULL, NULL),
(6, 6, 'user-006', 'Ordered by mistake', 'Rejected', 'Replacement', DATEADD(day, -1, GETDATE()), GETDATE(), 'Replacement not available'),
(7, 7, 'user-007', 'Defective wallet zip', 'Refunded', 'Refund', DATEADD(day, -3, GETDATE()), DATEADD(day, -2, GETDATE()), 'Refunded automatically'),
(8, 8, 'user-008', 'Incorrect book cover model', 'Requested', 'Replacement', GETDATE(), NULL, NULL),
(9, 1, 'user-001', 'Changed mind', 'Requested', 'Refund', GETDATE(), NULL, NULL),
(10, 2, 'user-002', 'Product not matching pictures', 'Requested', 'Refund', GETDATE(), NULL, NULL),
(11, 3, 'user-003', 'Defective dumbbell thread', 'Requested', 'Replacement', GETDATE(), NULL, NULL),
(12, 4, 'user-004', 'Too small size t-shirt', 'Requested', 'Replacement', GETDATE(), NULL, NULL),
(13, 5, 'user-005', 'Kettle plug is broken', 'Requested', 'Refund', GETDATE(), NULL, NULL),
(14, 6, 'user-006', 'Frying pan scratched', 'Requested', 'Refund', GETDATE(), NULL, NULL),
(15, 7, 'user-007', 'Decided to buy another color S24', 'Requested', 'Refund', GETDATE(), NULL, NULL);
SET IDENTITY_INSERT Returns OFF;
GO

-- 18. SEED REFUNDS (15 Refunds)
SET IDENTITY_INSERT Refunds ON;
INSERT INTO Refunds (RefundId, ReturnId, PaymentId, RazorpayRefundId, Amount, Status, RefundedAt, CreatedAt) VALUES
(1, 1, 1, 'ref_m1', 399.00, 'Processed', DATEADD(day, -4, GETDATE()), DATEADD(day, -4, GETDATE())),
(2, 2, 2, 'ref_m2', 60000.00, 'Pending', NULL, DATEADD(day, -3, GETDATE())),
(3, 7, 7, 'ref_m7', 1598.00, 'Processed', DATEADD(day, -2, GETDATE()), DATEADD(day, -2, GETDATE())),
(4, 1, 1, 'ref_m1_extra', 0.00, 'Failed', NULL, GETDATE()),
(5, 2, 2, 'ref_m2_partial', 50.00, 'Pending', NULL, GETDATE()),
(6, 7, 7, 'ref_m7_partial', 100.00, 'Processed', GETDATE(), GETDATE()),
(7, 3, 3, 'ref_m3_mock', 1197.00, 'Failed', NULL, GETDATE()),
(8, 4, 4, 'ref_m4_mock', 2295.00, 'Pending', NULL, GETDATE()),
(9, 5, 5, 'ref_m5_mock', 998.00, 'Processed', GETDATE(), GETDATE()),
(10, 6, 6, 'ref_m6_mock', 1499.00, 'Processed', GETDATE(), GETDATE()),
(11, 8, 8, 'ref_m8_mock', 1199.00, 'Pending', NULL, GETDATE()),
(12, 9, 9, 'ref_m9_mock', 21999.00, 'Processed', GETDATE(), GETDATE()),
(13, 10, 10, 'ref_m10_mock', 2398.00, 'Processed', GETDATE(), GETDATE()),
(14, 11, 11, 'ref_m11_mock', 3999.00, 'Failed', NULL, GETDATE()),
(15, 12, 12, 'ref_m12_mock', 85000.00, 'Processed', GETDATE(), GETDATE());
SET IDENTITY_INSERT Refunds OFF;
GO

PRINT '15+ rows of sample seed data successfully populated in all 17 tables!';
