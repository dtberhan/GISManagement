SELECT *
FROM sys.dm_exec_requests
WHERE database_id = DB_ID('GISManagementDB');
KILL 74;