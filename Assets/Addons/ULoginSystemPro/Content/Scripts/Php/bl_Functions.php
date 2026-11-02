<?php

/**
 * Database Functions Utility Class
 * 
 * Provides comprehensive database operation utilities including:
 * - User data management and retrieval
 * - Safe and legacy query operations
 * - Parameter validation and sanitization
 * - Prepared statement wrappers
 * - Data format conversion utilities
 * 
 * @version 2.5.0
 * @author Lovatto
 */

declare(strict_types=1);

require_once "bl_Common.php";

/**
 * Database functions utility class
 * 
 * This class maintains exact compatibility with existing code while
 * implementing modern PHP security practices and error handling.
 * Enhanced with query result caching and performance optimizations.
 */
class Functions
{
    private mysqli $conn;
    private array $userCache = []; // Simple in-memory cache for user data
    private int $cacheTimeout = 300; // 5 minutes cache timeout

    /**
     * Constructor
     * 
     * @param mysqli $connection Database connection
     */
    public function __construct(mysqli $connection)
    {
        $this->conn = $connection;
    }

    /**
     * OBSOLETE! Update a single column data in the bl_game_users table for the given player account.
     * same function of sql UPDATE query
     *
     * @param string $field the name of the column that will be update
     * @param mixed $value the value to update the column with
     * @param string $where the database table column to filter the records from the bl_game_users table same as the default WHERE clause in sql
     * @param mixed $identifier the condition of the sql query, can be anything you want to match the where capsule with e.g id, name, nick, ip, etc...
     * @return bool true if the update query success, false if fail or the update value is the same than was before
     * @deprecated Use update_user_row_safe instead
     */
    public function update_user_row(string $field, $value, string $where, $identifier): bool
    {
        return $this->update_user_row_safe($field, $value, $where, $identifier);
    }

    /**
     * Update a single column data in the bl_game_users table for the given player account.
     * same function of sql UPDATE query
     *
     * @param string $field the name of the column that will be update
     * @param mixed $value the value to update the column with
     * @param string $where the database table column to filter the records from the bl_game_users table same as the default WHERE clause in sql
     * @param mixed $identifier the condition of the sql query, can be anything you want to match the where capsule with e.g id, name, nick, ip, etc...
     * @return bool true if the update query success, false if fail
     */
    public function update_user_row_safe(string $field, $value, string $where, $identifier): bool
    {
        try {
            // Manual input validation
            if (!$this->validate_sql_parameter($field)) {
                error_log("Invalid field parameter in update_user_row_safe: {$field}");
                echo "Invalid parameters provided.";
                return false;
            }

            if (!$this->validate_sql_parameter($where)) {
                error_log("Invalid where parameter in update_user_row_safe: {$where}");
                echo "Invalid parameters provided.";
                return false;
            }

            $sql = "UPDATE " . PLAYERS_DB . " SET {$field} = ? WHERE {$where} = ?";
            $stmt = $this->conn->prepare($sql);

            if (!$stmt) {
                throw new RuntimeException('Failed to prepare update query: ' . mysqli_error($this->conn));
            }

            $stmt->bind_param('ss', $value, $identifier);
            $success = $stmt->execute();
            $this->closeStmt($stmt);

            // Invalidate cache for affected user(s)
            if ($success) {
                if ($where === 'id') {
                    $this->invalidateUserCache((int)$identifier);
                } else {
                    // For non-ID updates, clear entire cache to be safe
                    $this->clearCache();
                }
            }

            return $success;
        } catch (Exception $e) {
            error_log("update_user_row_safe error: " . $e->getMessage());
            echo mysqli_error($this->conn);
            return false;
        }
    }

    /**
     * OBSOLETE! Update multiple columns in the bl_game_users table for the given player account.
     *
     * @param mixed $fields the columns names to be updated
     * @param mixed $values the values to update the columns with, it have to match with the {fields} array in order and length
     * @param string $where the database table column to filter the records from the bl_game_users table same as the default WHERE clause in sql
     * @param mixed $identifier the condition of the sql query, can be anything you want to match the where capsule with e.g id, name, nick, ip, etc...
     * @return bool true if the update query success, false if fail or the update values are the same than were before
     * @deprecated Use update_user_data_safe instead
     */
    public function update_user_data($fields, $values, string $where, $identifier): bool
    {
        try {
            $inserts = $this->string_to_assoc_array($fields, $values);
            if (!is_array($inserts)) {
                error_log("Invalid format in update_user_data, couldn't parse fields and values.");
                die("Invalid format, couldn't parse fields and values.");
            }

            $sql = "UPDATE " . PLAYERS_DB . " SET ";
            foreach (array_keys($inserts) as $key) {
                $sql .= $key . "='" . $inserts[$key] . "', ";
            }
            $sql = rtrim($sql, ", ");
            $sql .= " WHERE " . $where . "='" . $identifier . "'";
            $this->Query($sql);

            return mysqli_affected_rows($this->conn) > 0;
        } catch (Exception $e) {
            error_log("Legacy update_user_data error: " . $e->getMessage());
            return false;
        }
    }

    /**
     * Update multiple columns in the bl_game_users table for the given player account.
     *
     * @param mixed $fields the columns names to be updated
     * @param mixed $values the values to update the columns with, it have to match with the {fields} array in order and length
     * @param string $where the database table column to filter the records from the bl_game_users table same as the default WHERE clause in sql
     * @param mixed $identifier the condition of the sql query, can be anything you want to match the where capsule with e.g id, name, nick, ip, etc...
     * @param bool $override true to replace values, false to add to existing values
     * @return bool true if the update query success, false if fail or the update values are the same than were before
     */
    public function update_user_data_safe($fields, $values, string $where, $identifier, bool $override = true): bool
    {
        try {
            $inserts = $this->string_to_assoc_array($fields, $values);
            if (!is_array($inserts)) {
                error_log("Invalid format in update_user_data_safe, couldn't parse fields and values.");
                die("Invalid format, couldn't parse fields and values.");
            }

            if (!$this->validate_sql_parameter($where)) {
                error_log("Invalid where parameter in update_user_data_safe: {$where}");
                echo "Invalid parameters provided.";
                return false;
            }

            $sql = "UPDATE " . PLAYERS_DB . " SET ";
            $paramTypes = '';
            $paramValues = [];

            foreach (array_keys($inserts) as $key) {
                if (!$this->validate_sql_parameter($key)) {
                    error_log("Invalid key parameter in update_user_data_safe: {$key}");
                    echo "Invalid parameters provided.";
                    return false;
                }

                $isNumeric = filter_var($inserts[$key], FILTER_VALIDATE_INT) !== false;
                if ($isNumeric) {
                    // Replace the string value with the int value
                    $inserts[$key] = (int)$inserts[$key];
                }

                if (!$override && $isNumeric) {
                    $sql .= $key . "=" . $key . "+?, ";
                } else {
                    $sql .= $key . "=?, ";
                }

                $paramTypes .= 's';
                $paramValues[] = $inserts[$key];
            }

            $sql = rtrim($sql, ", ");
            $sql .= " WHERE " . $where . "=?";
            $paramTypes .= 's';
            $paramValues[] = $identifier;

            $stmt = $this->conn->prepare($sql);
            if (!$stmt) {
                throw new RuntimeException('Failed to prepare update data query: ' . mysqli_error($this->conn));
            }

            // Create references for bind_param
            $bindValues = [$paramTypes];
            foreach ($paramValues as $key => $value) {
                $bindValues[] = &$paramValues[$key];
            }

            call_user_func_array([$stmt, 'bind_param'], $bindValues);
            $success = $stmt->execute();
            $this->closeStmt($stmt);

            return $success;
        } catch (Exception $e) {
            error_log("update_user_data_safe error: " . $e->getMessage());
            echo mysqli_error($this->conn);
            return false;
        }
    }

    /**
     * Get an user data from the bl_game_users table by the given identifier.
     * This returns all the bl_game_users table columns of the player in case this is found.
     *
     * @param string $field can by any of the user table (bl_game_users) columns name e.g id, name, nick, ip, etc...
     * @param mixed $value the value to search for in the query (same function of WHERE in sql)
     * @return array|false all rows from bl_game_users table of the query result or false if not match have been found
     */
    public function get_user_by(string $field, $value)
    {
        try {
            if (!$this->validate_sql_parameter($field)) {
                error_log("Invalid field parameter in get_user_by: {$field}");
                echo "Invalid parameters provided.";
                return false;
            }

            $sql = "SELECT * FROM " . PLAYERS_DB . " WHERE " . $field . "=?";
            $stmt = $this->conn->prepare($sql);

            if (!$stmt) {
                error_log("Failed to prepare get_user_by query: " . mysqli_error($this->conn));
                echo mysqli_error($this->conn);
                return false;
            }

            $stmt->bind_param('s', $value);

            if (!$stmt->execute()) {
                $this->closeStmt($stmt);
                error_log("Failed to execute get_user_by query: " . mysqli_error($this->conn));
                echo mysqli_error($this->conn);
                return false;
            }

            $stmt->store_result();
            if ($stmt->num_rows === 0) {
                $this->closeStmt($stmt);
                return false;
            }

            $row = $this->fetchAssocStatement($stmt);
            $this->closeStmt($stmt);
            return $row;
        } catch (Exception $e) {
            error_log("get_user_by error: " . $e->getMessage());
            echo mysqli_error($this->conn);
            return false;
        }
    }

    /**
     * Get a single row from the user (bl_game_users table)
     * Similar to {get_user_by(...)} with the difference that this return only the specified column
     *
     * @param mixed $user_id the player account ID = the bl_game_users id column value of the player account
     * @param string $row_name the name of the column from where the data will be fetch;
     * @return mixed the expected column data (can be a string or int) or empty string if fails
     */
    public function get_user_row($user_id, string $row_name)
    {
        try {
            // Check cache first for performance
            $cacheKey = "user_{$user_id}";
            if (
                isset($this->userCache[$cacheKey]) &&
                (time() - $this->userCache[$cacheKey]['timestamp']) < $this->cacheTimeout
            ) {
                $result = $this->userCache[$cacheKey]['data'];
            } else {
                $result = $this->get_user_by('id', $user_id);
                if ($result !== false) {
                    // Cache the result
                    $this->userCache[$cacheKey] = [
                        'data' => $result,
                        'timestamp' => time()
                    ];
                    // Clean old cache entries
                    $this->cleanCache();
                }
            }

            if ($result === false) {
                return '';
            }
            return $result[$row_name] ?? '';
        } catch (Exception $e) {
            error_log("get_user_row error: " . $e->getMessage());
            return '';
        }
    }

    /**
     * Optimized method to get multiple user rows at once
     * This reduces database round trips for bulk operations
     * 
     * @param array $user_ids Array of user IDs to fetch
     * @param array $columns Array of column names to fetch (optional)
     * @return array Associative array with user_id => user_data
     */
    public function get_users_bulk(array $user_ids, array $columns = ['*']): array
    {
        if (empty($user_ids)) {
            return [];
        }

        try {
            // Sanitize columns to prevent SQL injection
            $validColumns = [
                'id',
                'name',
                'nick',
                'kills',
                'deaths',
                'score',
                'assist',
                'coins',
                'purchases',
                'meta',
                'clan',
                'playtime',
                'email',
                'active',
                'ip',
                'friends',
                'status',
                'verify',
                'user_date'
            ];

            if ($columns === ['*']) {
                $columnStr = '*';
            } else {
                $safeColumns = array_intersect($columns, $validColumns);
                if (empty($safeColumns)) {
                    return [];
                }
                $columnStr = implode(', ', $safeColumns);
            }

            // Build placeholders for IN clause
            $placeholders = str_repeat('?,', count($user_ids) - 1) . '?';
            $sql = "SELECT {$columnStr} FROM " . PLAYERS_DB . " WHERE id IN ({$placeholders})";

            $stmt = $this->conn->prepare($sql);
            if (!$stmt) {
                error_log("Failed to prepare get_users_bulk query: " . mysqli_error($this->conn));
                return [];
            }

            // Bind all user IDs
            $types = str_repeat('i', count($user_ids));
            $stmt->bind_param($types, ...$user_ids);

            if (!$stmt->execute()) {
                $this->closeStmt($stmt);
                error_log("Failed to execute get_users_bulk query: " . mysqli_error($this->conn));
                return [];
            }

            $result = $stmt->get_result();
            $users = [];

            while ($row = $result->fetch_assoc()) {
                $users[$row['id']] = $row;

                // Cache individual user data
                $cacheKey = "user_{$row['id']}";
                $this->userCache[$cacheKey] = [
                    'data' => $row,
                    'timestamp' => time()
                ];
            }

            $this->closeStmt($stmt);
            $this->cleanCache();

            return $users;
        } catch (Exception $e) {
            error_log("get_users_bulk error: " . $e->getMessage());
            return [];
        }
    }

    /**
     * Optimized user existence check with caching
     * 
     * @param int $user_id the player database id from the bl_game_users table
     * @return bool true if the user exists, false otherwise
     */
    public function user_exist_cached(int $user_id): bool
    {
        // Check cache first
        $cacheKey = "exists_{$user_id}";
        if (
            isset($this->userCache[$cacheKey]) &&
            (time() - $this->userCache[$cacheKey]['timestamp']) < $this->cacheTimeout
        ) {
            return $this->userCache[$cacheKey]['data'];
        }

        $exists = $this->user_exist($user_id);

        // Cache the result
        $this->userCache[$cacheKey] = [
            'data' => $exists,
            'timestamp' => time()
        ];

        return $exists;
    }

    /**
     * Clean expired cache entries
     */
    private function cleanCache(): void
    {
        if (count($this->userCache) < 100) return; // Only clean if cache is getting large

        $currentTime = time();
        foreach ($this->userCache as $key => $entry) {
            if (($currentTime - $entry['timestamp']) > $this->cacheTimeout) {
                unset($this->userCache[$key]);
            }
        }
    }

    /**
     * Clear the entire cache (useful after data modifications)
     */
    public function clearCache(): void
    {
        $this->userCache = [];
    }

    /**
     * Invalidate specific user from cache
     * 
     * @param int $user_id User ID to invalidate
     */
    public function invalidateUserCache(int $user_id): void
    {
        unset($this->userCache["user_{$user_id}"]);
        unset($this->userCache["exists_{$user_id}"]);
    }

    /**
     * Check if the account with the given id exist in the database
     *
     * @param int $user_id the player database id from the bl_game_users table
     * @return bool true if the an the user account with the given id exist in the database, false otherwise
     */
    public function user_exist(int $user_id): bool
    {
        try {
            $sql = "SELECT 1 FROM " . PLAYERS_DB . " WHERE id=? LIMIT 1";
            $stmt = $this->conn->prepare($sql);

            if (!$stmt) {
                error_log("Failed to prepare user_exist query: " . mysqli_error($this->conn));
                echo mysqli_error($this->conn);
                return false;
            }

            $stmt->bind_param('i', $user_id);

            if (!$stmt->execute()) {
                $this->closeStmt($stmt);
                error_log("Failed to execute user_exist query: " . mysqli_error($this->conn));
                return false;
            }

            $stmt->store_result();
            $exists = ($stmt->num_rows > 0);
            $this->closeStmt($stmt);

            return $exists;
        } catch (Exception $e) {
            error_log("user_exist error: " . $e->getMessage());
            return false;
        }
    }

    /**
     * Check if the account with the given conditional and id exist in the database
     * similar to {UserExist} with the difference that in this function you can identify the account with
     * other property than the id e.g with the nickname of the account
     *
     * @param string $where the database table column to filter the records from the bl_game_users table same as the default WHERE clause in sql
     * @param mixed $index the condition of the sql query, can't be anything you want to match the where capsule with
     * @return bool true if the an the user account with the given identifier exist in the database, false otherwise
     */
    public function user_exist_custom(string $where, $index): bool
    {
        try {
            if (!$this->validate_sql_parameter($where)) {
                error_log("Invalid where parameter in user_exist_custom: {$where}");
                echo "Invalid parameters provided.";
                return false;
            }

            $sql = "SELECT 1 FROM " . PLAYERS_DB . " WHERE {$where}=? LIMIT 1";
            $stmt = $this->conn->prepare($sql);

            if (!$stmt) {
                error_log("Failed to prepare user_exist_custom query: " . mysqli_error($this->conn));
                echo mysqli_error($this->conn);
                return false;
            }

            $stmt->bind_param('s', $index);

            if (!$stmt->execute()) {
                $this->closeStmt($stmt);
                error_log("Failed to execute user_exist_custom query: " . mysqli_error($this->conn));
                return false;
            }

            $stmt->store_result();
            $exists = ($stmt->num_rows > 0);
            $this->closeStmt($stmt);

            return $exists;
        } catch (Exception $e) {
            error_log("user_exist_custom error: " . $e->getMessage());
            return false;
        }
    }

    /**
     * OBSOLETE, use query_safe(...) instead.
     * Execute a mysqli query and exit on error.
     *
     * @param string $query SQL query to execute
     * @return mysqli_result|bool Query result
     * @deprecated Use prepared statements instead
     */
    public function Query(string $query)
    {
        try {
            $result = mysqli_query($this->conn, $query);
            if (mysqli_error($this->conn)) {
                error_log("Legacy Query error: " . mysqli_error($this->conn));
                die(mysqli_error($this->conn));
            }
            return $result;
        } catch (Exception $e) {
            error_log("Legacy Query exception: " . $e->getMessage());
            die($e->getMessage());
        }
    }

    /**
     * Execute multiple mysqli query and exit on error.
     *
     * @param string $query Multiple SQL queries separated by semicolons
     * @return bool True if all queries executed successfully
     */
    public function multiple_query(string $query): bool
    {
        try {
            $finalResult = mysqli_multi_query($this->conn, $query);

            if ($finalResult) {
                do {
                    $result = mysqli_store_result($this->conn);
                    if ($result && mysqli_error($this->conn) === '') {
                        mysqli_free_result($result);
                    } elseif (mysqli_error($this->conn) !== '') {
                        throw new RuntimeException('Multi query error: ' . mysqli_error($this->conn));
                    }
                } while (mysqli_more_results($this->conn) && mysqli_next_result($this->conn));
            } else {
                throw new RuntimeException('Multi Query Fail: ' . mysqli_error($this->conn));
            }

            return $finalResult;
        } catch (Exception $e) {
            error_log("multiple_query error: " . $e->getMessage());
            die('Multi Query Fail: ' . mysqli_error($this->conn));
        }
    }

    /**
     * Execute a mysqli query and exit on error.
     *
     * @param string $sql SQL query with placeholders
     * @param string $sql_types Parameter types string
     * @param array $parameters Array of parameters
     * @return bool True if query executed successfully
     */
    public function query_safe(string $sql, string $sql_types, array $parameters): bool
    {
        try {
            $stmt = $this->conn->prepare($sql);

            if (!$stmt) {
                error_log("Failed to prepare query_safe statement: " . mysqli_error($this->conn));
                echo mysqli_error($this->conn);
                return false;
            }

            // Create references for bind_param
            $bindValues = [$sql_types];
            foreach ($parameters as $key => $value) {
                $bindValues[] = &$parameters[$key];
            }

            call_user_func_array([$stmt, 'bind_param'], $bindValues);
            $success = $stmt->execute();
            $this->closeStmt($stmt);

            return $success;
        } catch (Exception $e) {
            error_log("query_safe error: " . $e->getMessage());
            echo mysqli_error($this->conn);
            return false;
        }
    }

    /**
     * Convert a string formatted queries into an associative array (| is the separator)
     * e.g an http request query could be 'nick|score|coins' for the keys and 'MasterPlayer|100|5' for the values
     * if we want pass these in this function we will get an associative array with the keys as the array keys and values as the array values e.g:
     * [{'nick' => MasterPlayer, 'score' => 100, 'coin' => 5]
     *
     * @param mixed $fields the string formatted array, e.g: 'nick|score|coins' or array
     * @param mixed $values the string formatted values, e.g: 'MasterPlayer|100|5' or array
     * @param string $separator the separator character (default: '|')
     * @return array|false the associative array with the fields as keys and values as the values.
     */
    public function string_to_assoc_array($fields, $values, string $separator = '|')
    {
        try {
            $array_fields = $fields;
            $array_values = $values;

            if (!is_array($fields)) {
                $array_fields = explode($separator, (string)$fields);
            }

            if (!is_array($values)) {
                $array_values = explode($separator, (string)$values);
            }

            if (count($array_fields) !== count($array_values)) {
                error_log("Mismatch in fields and values count in string_to_assoc_array");
                return false;
            }

            return array_combine($array_fields, $array_values);
        } catch (Exception $e) {
            error_log("string_to_assoc_array error: " . $e->getMessage());
            return false;
        }
    }

    /**
     * Convert an associative array into a string UPDATE formatted query
     * e.g an associative array could be ['nick' => 'MasterPlayer', 'score' => 100, 'coins' => 5]
     * if we want pass this in this function we will get a string formatted for UPDATE queries e.g: 'nick = 'MasterPlayer', score = '100', coins = '5'
     *
     * @param array $data the associative array with the fields as keys and values as the values.
     * @param mysqli $link Database connection for escaping
     * @return string the string formatted array, e.g: 'nick = MasterPlayer, score = 100'
     * @deprecated Use prepared statements instead
     */
    public function assoc_array_to_update_string(array $data, mysqli $link): string
    {
        try {
            $pairs = [];
            foreach ($data as $key => $value) {
                // Escape the key and value to prevent SQL injection
                $escaped_key = mysqli_real_escape_string($link, (string)$key);
                $escaped_value = mysqli_real_escape_string($link, (string)$value);
                $pairs[] = "`{$escaped_key}` = '{$escaped_value}'";
            }
            return implode(', ', $pairs);
        } catch (Exception $e) {
            error_log("assoc_array_to_update_string error: " . $e->getMessage());
            return '';
        }
    }

    /**
     * Add or Deduct coins to an account
     *
     * @param int $coins the number of coins to add or deduct to the account.
     * @param int $coinID the MFPS virtual coin id, by default 0 = for the XP coin, 1 = Gold coin
     * @param mixed $user_id The player account id, id = the bl_game_users > id column
     * @param int $op type of operation, 1 for add coins to the existing coins of the player account, 0 to deduct
     * @return string returns the new coins total formatted e.g 1000&500 = 1000 XP coins and 500 Gold coins, & = the separator.
     */
    public function insert_coins(int $coins, int $coinID, $user_id, int $op = 1): string
    {
        try {
            $current_coins_row = $this->get_user_row($user_id, 'coins');
            $split_coins = explode('&', (string)$current_coins_row);
            $current_coin = (int)($split_coins[$coinID] ?? 0);

            if ($op === 1) {
                $current_coin = $current_coin + $coins;
            } else {
                $current_coin = max(0, $current_coin - $coins); // Prevent negative coins
            }

            $split_coins[$coinID] = (string)$current_coin;
            return implode('&', $split_coins);
        } catch (Exception $e) {
            error_log("insert_coins error: " . $e->getMessage());
            return '';
        }
    }

    /**
     * Validate string as a sql parameter without special sql characters.
     *
     * @param string $sql The parameter to validate
     * @return bool True if parameter is valid
     */
    public function validate_sql_parameter(string $sql): bool
    {
        try {
            // Check for dangerous SQL characters
            $dangerous_chars = ['=', ';', '--', '/*', '*/', 'union', 'select', 'insert', 'update', 'delete', 'drop'];

            $sql_lower = strtolower($sql);
            foreach ($dangerous_chars as $char) {
                if (strpos($sql_lower, $char) !== false) {
                    return false;
                }
            }

            // Additional validation for field names (alphanumeric, underscore only)
            return preg_match('/^[a-zA-Z_][a-zA-Z0-9_]*$/', $sql) === 1;
        } catch (Exception $e) {
            error_log("validate_sql_parameter error: " . $e->getMessage());
            return false;
        }
    }

    /**
     * Fetch parameters from prepared statement.
     *
     * @param mysqli_stmt $stmt Prepared statement
     * @return array|null Associative array of results or null
     */
    public function fetchAssocStatement(mysqli_stmt $stmt): ?array
    {
        try {
            if ($stmt->num_rows > 0) {
                $result = [];
                $md = $stmt->result_metadata();
                $params = [];

                if (!$md) {
                    return null;
                }

                while ($field = $md->fetch_field()) {
                    $params[] = &$result[$field->name];
                }

                call_user_func_array([$stmt, 'bind_result'], $params);

                if ($stmt->fetch()) {
                    return $result;
                }
            }

            return null;
        } catch (Exception $e) {
            error_log("fetchAssocStatement error: " . $e->getMessage());
            return null;
        }
    }

    /**
     * Cleanup function to close statement and return connection to pool.
     *
     * @param mysqli_stmt|null $stmt Statement to close
     * @param mysqli|null $link Connection to return to pool
     */
    public function cleanup(?mysqli_stmt $stmt = null, ?mysqli $link = null): void
    {
        try {
            if ($stmt instanceof mysqli_stmt) {
                $stmt->close();
            }
            if ($link instanceof mysqli) {
                // Return connection to pool instead of closing it
                Connection::returnConnection($link);
            }
        } catch (Exception $e) {
            // Ignore cleanup errors
        }
    }

    /**
     * Close prepared statement
     *
     * @param mysqli_stmt|null $stmt Statement to close
     */
    private function closeStmt(?mysqli_stmt $stmt = null): void
    {
        try {
            if ($stmt instanceof mysqli_stmt) {
                $stmt->close();
            }
        } catch (Exception $e) {
            // Ignore cleanup errors
        }
    }
}
