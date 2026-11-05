<?php

/**
 * ULogin Pro - Core Configuration and Utilities
 * 
 * This is the central configuration and utility file for the ULogin Pro system.
 * It provides essential constants, database connections, and utility functions
 * that are used across all components of the system.
 * 
 * @version 2.5.0
 * @author Lovatto
 * @package ULoginPro
 */

declare(strict_types=1);

// Game and System Configuration Constants
const GAME_VERSION = '1.10.0'; // This has to match with the game client version.
const HOST_NAME = 'localhost';
const DATA_BASE_NAME = 'DB_NAME_HERE';
const DATA_BASE_USER = 'DB_USER_HERE';
const DATA_BASE_PASSWORD = 'DB_PASSWORD_HERE';
const SECRET_KEY = '123456'; //IMPORTANT! has to match with the SecretKey in the game client.

const PER_TO_PER_ENCRYPTION = true; // have to match with the Peer To Peer Encryption in the game client.
const ADMIN_EMAIL = 'no-reply@fps-mobile-online-gateway.com';
const GAME_NAME = 'Game Name Here';
const DEMO_MODE = false; // Set to true to disable certain actions for demo purposes.

// Email SMTP Configuration
const IS_SMTP = false;
const SMTP_HOST = "emaildomain.com";
const SMTP_USER = "no-reply@domain.com";
const SMTP_PASSWORD = "SMTP_PASSWORD";
const SMTP_PORT = 587; // Normally, 465 for SSL, 587 for TLS
const USE_TLS = true;

// Database table names - don't change these unless you know what you are doing.
define("PLAYERS_DB", "bl_game_users");
define("PURCHASES_DB", "bl_game_purchases");
define("BANS_DB", "bl_game_bans");

// Connection Pool Configuration
const CONNECTION_POOL_SIZE = 10; // Maximum number of connections in the pool
const CONNECTION_MAX_IDLE_TIME = 300; // Maximum idle time in seconds (5 minutes)
const CONNECTION_POOL_ENABLED = true; // Enable/disable connection pooling

// Include security functions
include_once("bl_Security.php");

// Error logging configuration - set to false in production
ini_set('log_errors', '1');
ini_set('error_log', __DIR__ . '/error_log.txt');

/**
 * Connection Pool Manager
 * 
 * Manages a pool of persistent database connections to improve performance
 * and reduce connection overhead. Provides transparent connection pooling
 * while maintaining backward compatibility with existing code.
 */
class ConnectionPool
{
    private static ?ConnectionPool $instance = null;
    private array $pool = [];
    private array $inUse = [];
    private array $connectionInfo = [];

    private function __construct() {}

    /**
     * Get singleton instance of the connection pool
     */
    public static function getInstance(): ConnectionPool
    {
        if (self::$instance === null) {
            self::$instance = new self();
        }
        return self::$instance;
    }

    /**
     * Get a connection from the pool or create a new one
     */
    public function getConnection(): mysqli
    {
        if (!CONNECTION_POOL_ENABLED) {
            return $this->createNewConnection();
        }

        // Clean up expired connections
        $this->cleanupExpiredConnections();

        // Try to get an available connection from the pool
        foreach ($this->pool as $id => $connection) {
            if ($this->isConnectionAlive($connection)) {
                // Move connection from pool to in-use
                unset($this->pool[$id]);
                $this->inUse[$id] = $connection;
                $this->connectionInfo[$id]['last_used'] = time();
                return $connection;
            } else {
                // Remove dead connection
                $this->removeConnection($id);
            }
        }

        // No available connections, create new one if under limit
        if (count($this->pool) + count($this->inUse) < CONNECTION_POOL_SIZE) {
            return $this->createPooledConnection();
        }

        // Pool is full, create a temporary connection
        return $this->createNewConnection();
    }

    /**
     * Return a connection to the pool
     */
    public function returnConnection(mysqli $connection): void
    {
        if (!CONNECTION_POOL_ENABLED) {
            mysqli_close($connection);
            return;
        }

        // Find the connection in the in-use list
        $connectionId = $this->findConnectionId($connection);

        if ($connectionId !== null && isset($this->inUse[$connectionId])) {
            // Move from in-use back to pool
            unset($this->inUse[$connectionId]);
            $this->pool[$connectionId] = $connection;
            $this->connectionInfo[$connectionId]['last_used'] = time();
        } else {
            // This is a temporary connection, close it
            mysqli_close($connection);
        }
    }

    /**
     * Create a new connection and add it to the pool
     */
    private function createPooledConnection(): mysqli
    {
        $connection = $this->createNewConnection();
        $connectionId = uniqid('conn_', true);

        $this->inUse[$connectionId] = $connection;
        $this->connectionInfo[$connectionId] = [
            'created' => time(),
            'last_used' => time(),
            'object_id' => spl_object_id($connection)
        ];

        return $connection;
    }

    /**
     * Create a new database connection
     */
    private function createNewConnection(): mysqli
    {
        $link = mysqli_connect(HOST_NAME, DATA_BASE_USER, DATA_BASE_PASSWORD, DATA_BASE_NAME);

        if (!$link) {
            throw new Exception("Database connection error: " . mysqli_connect_error());
        }

        // Set charset to UTF-8 for proper encoding
        mysqli_set_charset($link, 'utf8mb4');

        return $link;
    }

    /**
     * Check if a connection is still alive and usable
     */
    private function isConnectionAlive(mysqli $connection): bool
    {
        return mysqli_ping($connection);
    }

    /**
     * Find connection ID by connection object
     */
    private function findConnectionId(mysqli $connection): ?string
    {
        $objectId = spl_object_id($connection);

        foreach ($this->connectionInfo as $id => $info) {
            if ($info['object_id'] === $objectId) {
                return $id;
            }
        }

        return null;
    }

    /**
     * Remove a connection from the pool
     */
    private function removeConnection(string $connectionId): void
    {
        if (isset($this->pool[$connectionId])) {
            mysqli_close($this->pool[$connectionId]);
            unset($this->pool[$connectionId]);
        }

        if (isset($this->inUse[$connectionId])) {
            mysqli_close($this->inUse[$connectionId]);
            unset($this->inUse[$connectionId]);
        }

        unset($this->connectionInfo[$connectionId]);
    }

    /**
     * Clean up expired and unused connections
     */
    private function cleanupExpiredConnections(): void
    {
        $currentTime = time();

        foreach ($this->connectionInfo as $id => $info) {
            $idleTime = $currentTime - $info['last_used'];

            if ($idleTime > CONNECTION_MAX_IDLE_TIME) {
                $this->removeConnection($id);
            }
        }
    }

    /**
     * Get pool statistics for monitoring
     */
    public function getPoolStats(): array
    {
        return [
            'pool_size' => count($this->pool),
            'in_use' => count($this->inUse),
            'total_connections' => count($this->pool) + count($this->inUse),
            'max_pool_size' => CONNECTION_POOL_SIZE,
            'pool_enabled' => CONNECTION_POOL_ENABLED
        ];
    }

    /**
     * Close all connections in the pool (called on shutdown)
     */
    public function closeAllConnections(): void
    {
        foreach ($this->pool as $connection) {
            try {
                @mysqli_close($connection);
            } catch (\Throwable $e) {
            }
        }

        foreach ($this->inUse as $connection) {
            try {
                @mysqli_close($connection);
            } catch (\Throwable $e) {
            }
        }

        $this->pool = [];
        $this->inUse = [];
        $this->connectionInfo = [];
    }

    /**
     * Destructor - cleanup all connections
     */
    public function __destruct()
    {
        $this->closeAllConnections();
    }
}

/**
 * Database Connection Handler
 * 
 * Manages database connections with optional connection pooling
 * Used by all system components for database access
 */
class Connection
{
    /**
     * Establishes a connection to the database using connection pooling when available
     *
     * @return mysqli The database connection object
     * @throws Exception If the connection fails
     */
    public static function dbConnect(): mysqli
    {
        $pool = ConnectionPool::getInstance();
        return $pool->getConnection();
    }

    /**
     * Return a connection back to the pool instead of closing it
     * This should be called instead of mysqli_close() for pooled connections
     * 
     * @param mysqli $connection The connection to return
     * @return void
     */
    public static function returnConnection(mysqli $connection): void
    {
        $pool = ConnectionPool::getInstance();
        $pool->returnConnection($connection);
    }

    /**
     * Close a connection permanently (bypass pool)
     * Use this when you specifically need to close a connection
     * 
     * @param mysqli $connection The connection to close
     * @return void
     */
    public static function closeConnection(mysqli $connection): void
    {
        mysqli_close($connection);
    }

    /**
     * Executes a database query and returns the result
     * 
     * @deprecated Use prepared statements instead for security
     * @param mysqli $conn The database connection object
     * @param string $query The SQL query to be executed
     * @return mysqli_result|bool The result of the query, or false on failure
     * @throws Exception If the query fails
     */
    public static function Query(mysqli $conn, string $query)
    {
        $result = mysqli_query($conn, $query);

        if (!$result) {
            throw new Exception("Query failed: " . mysqli_error($conn));
        }

        return $result;
    }

    /**
     * Get connection pool statistics
     * 
     * @return array Pool statistics for monitoring
     */
    public static function getPoolStats(): array
    {
        $pool = ConnectionPool::getInstance();
        return $pool->getPoolStats();
    }
}

/**
 * Utility Functions Handler
 * 
 * Provides essential utility functions used throughout the system
 * including session management, encryption, sanitization, and more
 */
class Utils
{
    /**
     * Checks if session encryption is enabled and validates the session
     * 
     * @param string|null $sid The session ID to check
     * @return void
     */
    public static function check_session(?string $sid): void
    {
        if (PER_TO_PER_ENCRYPTION === false || !isset($sid)) {
            return;
        }

        CheckSession($sid);
    }

    /**
     * Encrypts the given plain text using AES encryption algorithm
     *
     * @param string $plain The plain text to be encrypted
     * @param string|null $sid The session ID used for encryption key derivation
     * @return string The encrypted text or original text if no session ID provided
     */
    public static function encrypt_aes(string $plain, ?string $sid): string
    {
        if (!isset($sid)) {
            return $plain;
        }

        $encrypted = AESencrypt($plain, $sid);
        return $encrypted ?? $plain;
    }

    /**
     * Sanitizes a variable for database use with comprehensive security measures
     *
     * @param mixed $value The value to be sanitized
     * @param mysqli|null $conn Optional database connection for escaping
     * @param string|null $sid Optional session ID for decryption
     * @return string The sanitized value
     */
    public static function sanitaze_var($value, ?mysqli $conn = null, ?string $sid = null): string
    {
        if (!isset($value)) {
            return '';
        }

        // Convert to string if not already
        $value = (string)$value;

        // Decrypt if encryption is enabled and session ID provided
        if (PER_TO_PER_ENCRYPTION && isset($sid)) {
            $decrypted = decrypt($value);
            $value = $decrypted ?? $value;
        }

        // Basic sanitization
        $value = trim($value);
        $value = addslashes($value);
        $value = stripslashes($value);

        // Additional database escaping if connection provided
        if (isset($conn)) {
            $value = mysqli_real_escape_string($conn, $value);
        }

        return $value;
    }

    /**
     * Gets the current file URL with specified protocol
     * 
     * @param string $Protocol The protocol to use (http:// or https://)
     * @return string The complete URL to the current directory
     */
    public static function get_current_file_url(string $Protocol = 'https://'): string
    {
        $host = $_SERVER['HTTP_HOST'] ?? 'localhost';
        $uri = $_SERVER['REQUEST_URI'] ?? '/';
        $path = substr($uri, 0, strrpos($uri, "/")) . "/";

        return $Protocol . $host . $path;
    }

    /**
     * Generates a secure hash using the provided parameters and secret key
     * 
     * @param string $parameters The parameters to hash
     * @return string The MD5 hash of parameters + secret key
     */
    public static function get_secret_hash(string $parameters): string
    {
        return md5($parameters . SECRET_KEY);
    }

    /**
     * Creates or gets an SQLite database instance with specified table
     * 
     * @param string $dbName The database filename
     * @param string $tableName The table name to create if database is new
     * @return SQLite3 The SQLite database instance
     * @throws Exception If database operations fail
     */
    public static function get_sqlite_db(string $dbName, string $tableName): SQLite3
    {
        try {
            // Ensure databases directory exists
            $dbDir = "databases";
            if (!file_exists($dbDir)) {
                mkdir($dbDir, 0755, true);
            }

            $dbPath = $dbDir . "/" . $dbName;
            $isNewDb = !file_exists($dbPath);

            $db = new SQLite3($dbPath);

            // Create table if this is a new database
            if ($isNewDb) {
                $sql = "CREATE TABLE IF NOT EXISTS " . $tableName . " (
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    state TEXT,
                    code TEXT
                )";
                $db->exec($sql);
            }

            return $db;
        } catch (Exception $e) {
            throw new Exception("SQLite database error: " . $e->getMessage());
        }
    }
}

// =============================================================================
// GLOBAL UTILITY FUNCTIONS - Backward Compatibility Layer
// =============================================================================
// These functions maintain the original API for backward compatibility

/**
 * Sanitizes a variable with basic security measures
 * 
 * @param mixed $variable The variable to sanitize
 * @param string|null $sid Optional session ID for decryption
 * @return string The sanitized variable
 */
function safe($variable, ?string $sid = null): string
{
    if (!isset($variable)) {
        return '';
    }

    // Convert to string
    $variable = (string)$variable;

    // Decrypt if encryption enabled and session ID provided
    if (PER_TO_PER_ENCRYPTION && isset($sid)) {
        $decrypted = decrypt($variable);
        $variable = $decrypted ?? $variable;
    }

    // Basic sanitization
    $variable = trim($variable);
    $variable = addslashes($variable);

    return $variable;
}

/**
 * Outputs content with optional encryption prefix
 * 
 * @param mixed $content The content to output
 * @param string|null $sid Optional session ID for encryption
 * @return void
 */
function EchoWithPrefix($content, ?string $sid = null): void
{
    Response($content, $sid);
}

/**
 * Outputs a success response
 * 
 * @return void
 */
function success_response(): void
{
    echo 'success';
}

/**
 * Outputs a failure response and sets HTTP 400 status
 * 
 * @return void
 */
function fail_response(): void
{
    echo 'fail';
    http_response_code(400);
}

/**
 * Outputs a formatted response with optional encryption
 * 
 * @param mixed $content The content to include in the response
 * @param string|null $sid Optional session ID for encryption
 * @return void
 */
function Response($content, ?string $sid = null): void
{
    try {
        $result = "success" . $content;

        // Apply encryption if enabled and session ID provided
        if (PER_TO_PER_ENCRYPTION && isset($sid)) {
            $encrypted = AESencrypt($result, $sid);
            $result = $encrypted ? "encrypt" . $encrypted : $result;
        }

        echo $result;
    } catch (Exception $e) {
        // Fallback to plain output if encryption fails
        echo "success" . $content;
        error_log("Response encryption failed: " . $e->getMessage());
    }
}
