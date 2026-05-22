-- DClutter API — seed data for the shiva database.
-- Safe to re-run: uses INSERT IGNORE so existing rows are left untouched.
USE shiva;

-- ----------------------------------------------------------------------------
-- Test user (User_ID = 1)
-- NOTE: AuthController compares User_Password in plain text, so the password is
-- stored as-is to keep login working. Username: testuser  Password: Test@1234
-- ----------------------------------------------------------------------------
INSERT IGNORE INTO Tbl_UserID
    (User_ID, User_DisplayName, User_Name, User_Email, User_Password, is_UserID_Active)
VALUES
    (1, 'Test User', 'testuser', 'testuser@dclutter.app', 'Test@1234', 1);

-- ----------------------------------------------------------------------------
-- Item types for the test user
-- ----------------------------------------------------------------------------
INSERT IGNORE INTO Tbl_ItemType_User (ItemType_ID, UserID_ItemTypeID, ItemType, ItemType_isActive) VALUES
    (1,  1, 'Activity',    1),
    (2,  1, 'Task',        1),
    (3,  1, 'Contact',     1),
    (4,  1, 'Document',    1),
    (5,  1, 'Credentials', 1),
    (6,  1, 'Note',        1),
    (7,  1, 'HyperLink',   1),
    (8,  1, 'Entity',      1),
    (9,  1, 'Location',    1),
    (10, 1, 'Knowledge',   1),
    (12, 1, 'Money',       1);

-- ----------------------------------------------------------------------------
-- Item type variants for the test user
-- ----------------------------------------------------------------------------
INSERT IGNORE INTO Tbl_ItemType_Variant_User
    (ItemType_Variant_ID, UserID_ItemType_VariantID, ItemType_ID, Variant_Name, Variant_IsActive, Variant_IsDeleted)
VALUES
    (1,  1, 1, 'Phone Call',     1, 0),
    (5,  1, 1, 'Online Meeting', 1, 0),
    (30, 1, 9, 'Location',       1, 0),
    (35, 1, 9, 'Address',        1, 0);
