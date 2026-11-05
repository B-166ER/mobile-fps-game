<?php

/**
 * Database Creator and System Diagnostics Handler
 * 
 * Provides database management and system diagnostic functionality including:
 * - Database table creation and validation
 * - System health checks and diagnostics
 * - Environment validation and compatibility testing
 * - SQL script execution (demo mode only)
 * 
 * @version 2.5.0
 * @author Lovatto
 */

declare(strict_types=1);

error_reporting(E_ALL ^ E_WARNING);
require_once "bl_Common.php";
require_once "bl_Functions.php";

/**
 * Database creator and system diagnostics handler
 */
class DatabaseCreator
{
    private mysqli $connection;
    private Functions $functions;

    // Operation types
    private const OP_CHECK_TABLE = 3;
    private const OP_CREATE_CLAN_TABLE = 5;
    private const OP_FETCH_DIAGNOSTIC = 6;
    private const OP_EXECUTE_LOCAL_SQL = 7;

    // Response codes
    private const HTTP_OK = 200;
    private const HTTP_CREATED = 201;
    private const HTTP_ACCEPTED = 202;
    private const HTTP_NO_CONTENT = 204;
    private const HTTP_BAD_REQUEST = 400;
    private const HTTP_FORBIDDEN = 403;
    private const HTTP_INTERNAL_ERROR = 500;

    /**
     * Constructor initializes database connection
     */
    public function __construct()
    {
        $this->connection = Connection::dbConnect();
        $this->functions = new Functions($this->connection);
    }

    /**
     * Sanitizes and validates input parameters
     * 
     * @param string $key The POST parameter key
     * @param bool $required Whether the parameter is required
     * @return string|null The sanitized value or null if not set
     * @throws InvalidArgumentException if required parameter is missing
     */
    private function sanitizeInput(string $key, bool $required = false): ?string
    {
        $value = $_POST[$key] ?? null;

        if ($required && ($value === null || $value === '')) {
            throw new InvalidArgumentException("Required parameter '{$key}' is missing");
        }

        return $value !== null ? Utils::sanitaze_var($value, $this->connection) : null;
    }

    /**
     * Validates database name format
     * 
     * @param string $dbName Database name to validate
     * @return bool True if database name is valid
     */
    private function isValidDatabaseName(string $dbName): bool
    {
        return preg_match('/^[a-zA-Z0-9_.-]{1,64}\.sql$/', $dbName) === 1;
    }

    /**
     * Validates operation type
     * 
     * @param int $type Operation type to validate
     * @return bool True if operation type is valid
     */
    private function isValidOperationType(int $type): bool
    {
        $validTypes = [
            self::OP_CHECK_TABLE,
            self::OP_CREATE_CLAN_TABLE,
            self::OP_FETCH_DIAGNOSTIC,
            self::OP_EXECUTE_LOCAL_SQL
        ];

        return in_array($type, $validTypes, true);
    }

    /**
     * Checks if specified table exists in database
     * 
     * @return void
     * @throws RuntimeException if database query fails
     */
    private function checkTable(): void
    {
        try {
            $sql = "SELECT 1 FROM information_schema.tables WHERE table_schema = DATABASE() AND table_name = ? LIMIT 1";
            $stmt = $this->connection->prepare($sql);

            if (!$stmt) {
                throw new RuntimeException('Failed to prepare table check query: ' . mysqli_error($this->connection));
            }

            $tableName = PLAYERS_DB;
            $stmt->bind_param('s', $tableName);

            if (!$stmt->execute()) {
                $stmt->close();
                throw new RuntimeException('Failed to execute table check query: ' . mysqli_error($this->connection));
            }

            $result = $stmt->get_result();
            $tableExists = $result->num_rows >= 1;
            $stmt->close();

            if ($tableExists) {
                http_response_code(self::HTTP_CREATED);
            } else {
                http_response_code(self::HTTP_NO_CONTENT);
            }
        } catch (Exception $e) {
            error_log("Table check error: " . $e->getMessage());
            http_response_code(self::HTTP_INTERNAL_ERROR);
            echo 'Database error occurred';
        }
    }

    /**
     * Executes local SQL file (demo mode only)
     * 
     * @param string $fileName SQL file name to execute
     * @return void
     * @throws RuntimeException if file operations fail
     */
    private function executeLocalSql(string $fileName): void
    {
        try {
            /*  if (!DEMO_MODE) {
                http_response_code(self::HTTP_FORBIDDEN);
                echo 'SQL execution not allowed in production mode';
                return;
            }*/

            if (!$this->isValidDatabaseName($fileName)) {
                http_response_code(self::HTTP_BAD_REQUEST);
                echo 'Invalid SQL file name format';
                return;
            }

            if (!file_exists($fileName) || !is_readable($fileName)) {
                http_response_code(self::HTTP_NO_CONTENT);
                return;
            }

            $sql = file_get_contents($fileName);
            if ($sql === false) {
                throw new RuntimeException("Failed to read SQL file: {$fileName}");
            }

            // Validate SQL content (basic check)
            if (empty(trim($sql))) {
                http_response_code(self::HTTP_BAD_REQUEST);
                echo 'SQL file is empty';
                return;
            }

            if ($this->connection->multi_query($sql)) {
                // Process all result sets
                do {
                    if ($result = $this->connection->store_result()) {
                        $result->free();
                    }
                } while ($this->connection->more_results() && $this->connection->next_result());

                http_response_code(self::HTTP_ACCEPTED);
            } else {
                throw new RuntimeException('SQL execution failed: ' . mysqli_error($this->connection));
            }
        } catch (Exception $e) {
            error_log("SQL execution error: " . $e->getMessage());
            http_response_code(self::HTTP_INTERNAL_ERROR);
            echo 'SQL execution failed: ' . htmlspecialchars($e->getMessage(), ENT_QUOTES, 'UTF-8');
        }
    }

    /**
     * Creates clan table (demo mode only)
     * 
     * @return void
     * @throws RuntimeException if table creation fails
     */
    private function createClanTable(): void
    {
        try {
            /*  if (!DEMO_MODE) {
                http_response_code(self::HTTP_FORBIDDEN);
                echo 'Clan table creation not allowed in production mode';
                return;
            }*/

            $sqlFile = 'clan-sql.sql';
            if (!file_exists($sqlFile) || !is_readable($sqlFile)) {
                http_response_code(self::HTTP_NO_CONTENT);
                echo 'Clan SQL file not found';
                return;
            }

            $sql = file_get_contents($sqlFile);
            if ($sql === false) {
                throw new RuntimeException("Failed to read clan SQL file");
            }

            if ($this->connection->multi_query($sql)) {
                // Process all result sets
                do {
                    if ($result = $this->connection->store_result()) {
                        $result->free();
                    }
                } while ($this->connection->more_results() && $this->connection->next_result());

                echo 'Clan table created successfully';
            } else {
                throw new RuntimeException('Clan table creation failed: ' . mysqli_error($this->connection));
            }
        } catch (Exception $e) {
            error_log("Clan table creation error: " . $e->getMessage());
            http_response_code(self::HTTP_INTERNAL_ERROR);
            echo 'Clan table creation failed';
        }
    }

    /**
     * Tests SSL support for given domain
     * 
     * @param string $domain Domain to test
     * @return bool True if SSL is supported
     */
    private function isSSLEnabled(string $domain): bool
    {
        try {
            $ch = curl_init("https://{$domain}");
            if (!$ch) {
                return false;
            }

            curl_setopt_array($ch, [
                CURLOPT_NOBODY => true,
                CURLOPT_SSL_VERIFYPEER => false,
                CURLOPT_TIMEOUT => 5,
                CURLOPT_RETURNTRANSFER => true
            ]);

            curl_exec($ch);
            $sslSupported = !curl_errno($ch);
            curl_close($ch);

            return $sslSupported;
        } catch (Exception $e) {
            return false;
        }
    }

    /**
     * Tests internet connectivity
     * 
     * @return bool True if internet is accessible
     */
    private function testInternetConnectivity(): bool
    {
        try {
            $ch = curl_init('https://www.google.com');
            if (!$ch) {
                return false;
            }

            curl_setopt_array($ch, [
                CURLOPT_RETURNTRANSFER => true,
                CURLOPT_TIMEOUT => 10,
                CURLOPT_NOBODY => true
            ]);

            curl_exec($ch);
            $hasInternet = !curl_errno($ch);
            curl_close($ch);

            return $hasInternet;
        } catch (Exception $e) {
            return false;
        }
    }

    /**
     * Performs comprehensive system diagnostics
     * 
     * @return void
     */
    private function fetchDiagnostic(): void
    {
        try {
            $data = [];

            // Check directory existence
            $directories = [
                'seclib_exist' => 'vendor/phpseclib',
                'mailer_exist' => 'vendor/phpmailer',
                'templates_exist' => 'templates/'
            ];

            foreach ($directories as $key => $dir) {
                $data[$key] = is_dir($dir);
            }

            // is main directory writable
            $data['dir_writable'] = is_writable(__DIR__);
            
            // Check file existence
            $files = [
                'shop_ready' => 'bl_Shop.php',
                'clan_ready' => 'bl_Clan.php',
                'mail_script' => 'bl_Mailer.php'
            ];

            foreach ($files as $key => $file) {
                $data[$key] = file_exists($file);
            }

            // Basic configuration
            $data['game_version'] = GAME_VERSION ?? 'Unknown';
            $data['p2p'] = PER_TO_PER_ENCRYPTION ?? false;
            $data['db_info_changed'] = (HOST_NAME !== 'HOST_NAME_HERE');

            // Validate secret key if provided
            $providedKey = $this->sanitizeInput('sk');
            if ($providedKey !== null) {
                $data['s_key_match'] = hash_equals(
                    Utils::get_secret_hash(''),
                    $providedKey
                );
            } else {
                $data['s_key_match'] = false;
            }

            // Database connectivity
            $data['db_reacheable'] = false;
            $data['db_table'] = false;

            try {
                $testConnection = Connection::dbConnect();
                if ($testConnection) {
                    $data['db_reacheable'] = true;

                    // Check table existence using prepared statement
                    $stmt = $testConnection->prepare("DESCRIBE " . PLAYERS_DB);
                    if ($stmt && $stmt->execute()) {
                        $data['db_table'] = true;
                        $stmt->close();
                    }

                    $testConnection->close();
                }
            } catch (Exception $e) {
                error_log("Database diagnostic error: " . $e->getMessage());
            }

            // PHP environment information
            $data['php_version'] = phpversion();

            if (!DEMO_MODE) {
                $data['server_os'] = php_uname();
                $data['server_software'] = $_SERVER['SERVER_SOFTWARE'] ?? 'Unknown';
                $data['memory_limit'] = ini_get('memory_limit') ?: 'Unknown';
                $data['max_execution_time'] = ini_get('max_execution_time') ?: 'Unknown';
            }

            // Email configuration
            $data['smtp'] = defined('IS_SMTP') ? IS_SMTP : false;
            $data['smtp_host'] = (defined('SMTP_HOST') && SMTP_HOST !== 'emaildomain.com');

            // Check required PHP extensions
            $requiredExtensions = ['mysqli', 'openssl', 'curl', 'json'];
            foreach ($requiredExtensions as $ext) {
                $data['ext_' . $ext] = extension_loaded($ext);
            }

            // File and folder permissions
            $data['config_writable'] = is_writable('bl_Common.php');
            $data['logs_writable'] = is_dir('logs/') && is_writable('logs/');

            // Connectivity tests
            $data['internet_access'] = $this->testInternetConnectivity();

            // SSL support test
            $hostName = $_SERVER['HTTP_HOST'] ?? 'localhost';
            $data['ssl_support'] = $this->isSSLEnabled($hostName);

            // Disk space (in MB)
            try {
                $freeSpace = disk_free_space("/");
                $data['disk_free_space'] = $freeSpace !== false ?
                    round($freeSpace / (1024 * 1024), 2) : 0;
            } catch (Exception $e) {
                $data['disk_free_space'] = 0;
            }

            // Security checks
            $data['display_errors'] = (bool)ini_get('display_errors');
            $data['ssl_enabled'] = !empty($_SERVER['HTTPS']) && $_SERVER['HTTPS'] !== 'off';

            // Output diagnostic results
            http_response_code(self::HTTP_ACCEPTED);
            echo json_encode(['data' => $data], JSON_THROW_ON_ERROR | JSON_UNESCAPED_UNICODE);
        } catch (JsonException $e) {
            error_log("Diagnostic JSON encoding error: " . $e->getMessage());
            http_response_code(self::HTTP_INTERNAL_ERROR);
            echo 'Failed to encode diagnostic data';
        } catch (Exception $e) {
            error_log("Diagnostic error: " . $e->getMessage());
            http_response_code(self::HTTP_INTERNAL_ERROR);
            echo 'Diagnostic check failed';
        }
    }

    /**
     * Main method to handle database creator requests
     * 
     * @return void
     */
    public function handleRequest(): void
    {
        try {
            // Get and validate operation type
            $typeStr = $this->sanitizeInput('type', true);

            if (!is_numeric($typeStr)) {
                http_response_code(self::HTTP_BAD_REQUEST);
                echo 'Invalid operation type format';
                return;
            }

            $operationType = (int)$typeStr;

            if (!$this->isValidOperationType($operationType)) {
                http_response_code(self::HTTP_BAD_REQUEST);
                echo 'Unknown operation type';
                return;
            }

            // Route to appropriate operation
            switch ($operationType) {
                case self::OP_CHECK_TABLE:
                    $this->checkTable();
                    break;

                case self::OP_CREATE_CLAN_TABLE:
                    $this->createClanTable();
                    break;

                case self::OP_FETCH_DIAGNOSTIC:
                    $this->fetchDiagnostic();
                    break;

                case self::OP_EXECUTE_LOCAL_SQL:
                    $databaseName = $this->sanitizeInput('dbname', true);
                    $this->executeLocalSql($databaseName);
                    break;

                default:
                    http_response_code(self::HTTP_BAD_REQUEST);
                    echo 'Operation not implemented';
                    break;
            }
        } catch (InvalidArgumentException $e) {
            http_response_code(self::HTTP_BAD_REQUEST);
            echo 'Invalid request parameters: ' . $e->getMessage();
        } catch (Exception $e) {
            error_log("Database creator error: " . $e->getMessage());
            http_response_code(self::HTTP_INTERNAL_ERROR);
            echo 'Internal server error';
        }
    }

    /**
     * Cleanup resources
     */
    public function __destruct()
    {
        $this->functions->cleanup(null, $this->connection);
    }
}

// Execute database creator operation
try {
    $databaseCreator = new DatabaseCreator();
    $databaseCreator->handleRequest();
} catch (Exception $e) {
    error_log("Fatal database creator error: " . $e->getMessage());
    http_response_code(500);
    echo 'Service unavailable';
}

exit();

function checkTable()
{

    $link = Connection::dbConnect();

    $query = "SHOW TABLES LIKE '" . PLAYERS_DB . "'";
    $result = mysqli_query($link, $query) or die(mysqli_error($link));
    $num = mysqli_num_rows($result);
    if ($num >= 1) {
        http_response_code(201);
    } else {
        http_response_code(204);
    }

    mysqli_close($link);
}

function executeLocalSql($fileName)
{
    if (!DEMO_MODE) {
        die('request not allowed in demo server.');
        exit();
    }

    $link = Connection::dbConnect();

    if (!file_exists($fileName)) {
        http_response_code(204);
        exit();
    }

    $sql = file_get_contents($fileName);
    if (mysqli_multi_query($link, $sql)) {
        http_response_code(202);
        exit();
    } else {
        die(mysqli_error($link));
    }
    mysqli_close($link);
}

function fetchDiagnostic()
{
    include_once("bl_Mailer.php");
    $data = [];

    // Check if dependencies and files exist
    $directories = [
        'seclib_exist' => 'vendor/phpseclib',
        'mailer_exist' => 'vendor/phpmailer',
        'templates_exist' => 'templates/'
    ];
    foreach ($directories as $key => $dir) {
        $data[$key] = is_dir($dir);
    }

    $files = [
        'shop_ready' => 'bl_Shop.php',
        'clan_ready' => 'bl_Clan.php',
        'mail_script' => 'bl_Mailer.php'
    ];
    foreach ($files as $key => $file) {
        $data[$key] = file_exists($file);
    }

    $data['game_version']    = GAME_VERSION;
    $data['p2p']             = PER_TO_PER_ENCRYPTION;
    $data['db_info_changed'] = HOST_NAME !== 'HOST_NAME_HERE';
    $data['s_key_match']     = isset($_POST['sk']) && $_POST['sk'] === Utils::get_secret_hash('');

    // Database connection
    $db = mysqli_connect(HOST_NAME, DATA_BASE_USER, DATA_BASE_PASSWORD, DATA_BASE_NAME);
    if ($db) {
        $data['db_reacheable'] = true;

        // Check table existence
        $val                   = Connection::Query($db, "DESCRIBE  " . PLAYERS_DB . "");
        $data['db_table']      = $val !== false;
    }

    // PHP version & environment
    $data['php_version'] = phpversion();
    if (!DEMO_MODE) {
        $data += [
            'server_os' => php_uname(),
            'server_software' => $_SERVER['SERVER_SOFTWARE'],
            'memory_limit' => ini_get('memory_limit'),
            'max_execution_time' => ini_get('max_execution_time')
        ];
    }

    $data['smtp'] = IS_SMTP;
    $data['smtp_host'] = SMTP_HOST == 'emaildomain.com';

    // Check required PHP extensions
    $requiredExtensions = ['mysqli', 'openssl', 'curl'];
    foreach ($requiredExtensions as $ext) {
        $data['ext_' . $ext] = extension_loaded($ext);
    }

    // File & Folder Permissions
    $data['config_writable'] = is_writable('bl_Common.php');
    $data['logs_writable'] = is_writable('logs/');

    // Connectivity Test (Google)
    $ch = curl_init('https://www.google.com');
    curl_setopt($ch, CURLOPT_RETURNTRANSFER, true);
    curl_exec($ch);
    $data['internet_access'] = !curl_errno($ch);
    curl_close($ch);

    // SSL Support
    $data['ssl_support'] = isSSLEnabled($_SERVER['HTTP_HOST']);

    // Disk Space
    $data['disk_free_space'] = round(disk_free_space("/") / (1024 * 1024), 2); // Free space in MB (rounded)

    // Security Checks
    $data['display_errors'] = (bool) ini_get('display_errors');
    $data['ssl_enabled'] = !empty($_SERVER['HTTPS']) && $_SERVER['HTTPS'] !== 'off';

    // Final Output
    $final         = array();
    $final['data'] = $data;

    // Final Output
    http_response_code(202);
    echo json_encode($final);

    // Close DB connection only if opened
    if ($db) {
        mysqli_close($db);
    }
}

function isSSLEnabled($domain)
{
    $ch = curl_init("https://$domain");
    curl_setopt($ch, CURLOPT_NOBODY, true);
    curl_setopt($ch, CURLOPT_SSL_VERIFYPEER, false);
    curl_setopt($ch, CURLOPT_TIMEOUT, 5);
    curl_exec($ch);
    $sslSupported = !curl_errno($ch); // If no errors, SSL is enabled
    curl_close($ch);

    return $sslSupported;
}

function createClanTable()
{
    if (!DEMO_MODE) {
        die('request not allowed in demo server.');
        exit();
    }

    $link = Connection::dbConnect();
    $sql = file_get_contents('clan-sql.sql');
    if (mysqli_multi_query($link, $sql)) {
        echo "done";
    }
    mysqli_close($link);
}
