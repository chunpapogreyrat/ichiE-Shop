SET IDENTITY_INSERT [Suppliers] ON;
INSERT INTO [Suppliers]([Id],[Name],[ContactGroup],[Address],[Email],[Phone],[Country],[ContractExpiry],[Status]) VALUES (1,N'Bandai Namco',N'Gunpla, Tokusatsu',N'Tokyo, Japan',N'contact@bandai.co.jp',N'0800 100 200',N'Nhật Bản','2026-12-31',N'Đối tác chính');
INSERT INTO [Suppliers]([Id],[Name],[ContactGroup],[Address],[Email],[Phone],[Country],[ContractExpiry],[Status]) VALUES (2,N'Good Smile Company',N'Nendoroid, Figure',N'Chiyoda, Japan',N'partner@goodsmile.jp',N'0800 200 300',N'Nhật Bản','2026-06-30',N'Đang nhập');
INSERT INTO [Suppliers]([Id],[Name],[ContactGroup],[Address],[Email],[Phone],[Country],[ContractExpiry],[Status]) VALUES (3,N'Kotobukiya',N'Model Kit, Figure',N'Tachikawa, Japan',N'business@kotobukiya.co.jp',N'0800 300 400',N'Nhật Bản','2027-03-31',N'Đang nhập');
INSERT INTO [Suppliers]([Id],[Name],[ContactGroup],[Address],[Email],[Phone],[Country],[ContractExpiry],[Status]) VALUES (4,N'T-SPARK',N'Zoids, Hobby line',N'Japan',N'support@tspark.jp',N'0800 400 500',N'Nhật Bản','2025-12-31',N'Pre-order');
SET IDENTITY_INSERT [Suppliers] OFF;
