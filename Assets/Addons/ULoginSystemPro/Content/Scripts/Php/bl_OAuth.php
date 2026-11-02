<?php

/**
 * OAuth Authentication Handler
 * 
 * Handles OAuth authentication flows including:
 * - HTTP requests for OAuth providers
 * - Authentication token validation
 * - OAuth redirect callbacks
 * - Session management for various providers (Facebook, Google, custom)
 * 
 * @version 2.5.0
 * @author Lovatto
 */

declare(strict_types=1);

require_once 'bl_Common.php';

/**
 * OAuth handler class
 */
class OAuthHandler
{
  private const AUTH_DB_NAME = 'authTokens';

  // Operation types
  private const OP_HTTP_REQUEST = 0;
  private const OP_FACEBOOK_AUTH = 1;
  private const OP_GOOGLE_AUTH = 2;
  private const OP_CUSTOM_AUTH = 3;
  private const OP_POPUP_SCRIPT = 4;

  // Database configurations for different providers
  private const PROVIDER_CONFIGS = [
    self::OP_FACEBOOK_AUTH => ['db' => 'fbSessionsdb', 'table' => 'fbSessions'],
    self::OP_GOOGLE_AUTH => ['db' => 'gSessionsdb', 'table' => 'gSessions']
  ];

  /**
   * Validates and sanitizes input parameters
   * 
   * @param string $key The input parameter key
   * @param bool $required Whether the parameter is required
   * @return string|null The sanitized value or null if not set
   * @throws InvalidArgumentException if required parameter is missing
   */
  private function sanitizeInput(string $key, bool $required = false): ?string
  {
    $value = $_POST[$key] ?? $_GET[$key] ?? null;

    if ($required && ($value === null || $value === '')) {
      throw new InvalidArgumentException("Required parameter '{$key}' is missing");
    }

    return $value !== null ? trim(strip_tags($value)) : null;
  }

  /**
   * Validates URL format and security
   * 
   * @param string $url The URL to validate
   * @return bool True if URL is valid and safe
   */
  private function isValidUrl(string $url): bool
  {
    if (!filter_var($url, FILTER_VALIDATE_URL)) {
      return false;
    }

    $parsedUrl = parse_url($url);
    if (!$parsedUrl || !isset($parsedUrl['scheme'], $parsedUrl['host'])) {
      return false;
    }

    // Only allow HTTPS for security
    if (!in_array($parsedUrl['scheme'], ['https'], true)) {
      return false;
    }

    // Prevent requests to localhost/private IPs
    $ip = gethostbyname($parsedUrl['host']);
    if (filter_var($ip, FILTER_VALIDATE_IP, FILTER_FLAG_NO_PRIV_RANGE | FILTER_FLAG_NO_RES_RANGE) === false) {
      return false;
    }

    return true;
  }

  /**
   * Makes secure HTTP request to OAuth provider
   * 
   * @param string $url The URL to request
   * @return void
   * @throws InvalidArgumentException if URL is invalid
   * @throws RuntimeException if cURL fails
   */
  private function makeHttpRequest(string $url): void
  {
    if (!$this->isValidUrl($url)) {
      throw new InvalidArgumentException('Invalid or unsafe URL provided');
    }

    $ch = curl_init();
    if ($ch === false) {
      throw new RuntimeException('Failed to initialize cURL');
    }

    curl_setopt_array($ch, [
      CURLOPT_URL => $url,
      CURLOPT_RETURNTRANSFER => true,
      CURLOPT_FOLLOWLOCATION => true,
      CURLOPT_MAXREDIRS => 3,
      CURLOPT_CONNECTTIMEOUT => 10,
      CURLOPT_TIMEOUT => 30,
      CURLOPT_USERAGENT => 'ULogin-OAuth/2.5.0',
      CURLOPT_POST => true,
      CURLOPT_HTTPHEADER => [
        'Content-Type: application/x-www-form-urlencoded',
        'Content-Length: 0'
      ],
      CURLOPT_SSL_VERIFYPEER => true,
      CURLOPT_SSL_VERIFYHOST => 2,
      CURLOPT_PROTOCOLS => CURLPROTO_HTTPS,
      CURLOPT_REDIR_PROTOCOLS => CURLPROTO_HTTPS
    ]);

    $response = curl_exec($ch);
    $httpCode = curl_getinfo($ch, CURLINFO_HTTP_CODE);
    $error = curl_error($ch);
    curl_close($ch);

    if ($response === false) {
      throw new RuntimeException('cURL request failed: ' . $error);
    }

    if ($httpCode >= 400) {
      throw new RuntimeException('HTTP request failed with status: ' . $httpCode);
    }

    echo $response;
  }

  /**
   * Validates authentication state parameter
   * 
   * @param string $state The state parameter to validate
   * @return bool True if state is valid
   */
  private function isValidState(string $state): bool
  {
    // State should be alphanumeric and reasonable length
    return preg_match('/^[a-zA-Z0-9_-]{5,128}$/', $state) === 1;
  }

  /**
   * Validates authorization code parameter
   * 
   * @param string $code The authorization code to validate
   * @return bool True if code is valid
   */
  private function isValidAuthCode(string $code): bool
  {
    // Authorization codes are typically alphanumeric with some special chars
    return preg_match('/^[a-zA-Z0-9._-]{10,512}$/', $code) === 1;
  }

  /**
   * Checks authentication passport in database
   * 
   * @param string $dbName Database name
   * @param string $tableName Table name (optional, defaults to dbName)
   * @return void
   */
  private function checkAuthPassport(string $dbName, string $tableName = ''): void
  {
    $tableName = $tableName ?: $dbName;
    $state = $this->sanitizeInput('state', true);

    if (!$this->isValidState($state)) {
      http_response_code(400);
      echo 'Invalid state parameter';
      return;
    }

    try {
      $db = Utils::get_sqlite_db("{$tableName}.db", $dbName);
      if (!$db) {
        throw new RuntimeException("Unable to access database: {$dbName}");
      }

      // Use prepared statement to prevent SQL injection
      $stmt = $db->prepare("SELECT state, code FROM {$dbName} WHERE state = :state");
      if (!$stmt) {
        throw new RuntimeException("Failed to prepare statement: " . $db->lastErrorMsg());
      }

      $stmt->bindParam(':state', $state, SQLITE3_TEXT);
      $result = $stmt->execute();

      if (!$result) {
        throw new RuntimeException("Query execution failed: " . $db->lastErrorMsg());
      }

      $row = $result->fetchArray(SQLITE3_ASSOC);

      if ($row && isset($row['state'], $row['code'])) {
        // Found the authentication record
        echo "success|{$row['state']}|{$row['code']}";

        // Clean up the used token
        $deleteStmt = $db->prepare("DELETE FROM {$dbName} WHERE state = :state");
        if ($deleteStmt) {
          $deleteStmt->bindParam(':state', $state, SQLITE3_TEXT);
          $deleteStmt->execute();
        }
      } else {
        echo 'not found';
      }

      $db->close();
    } catch (Exception $e) {
      error_log("OAuth passport check error: " . $e->getMessage());
      http_response_code(500);
      echo 'Database error occurred';
    }
  }

  /**
   * Handles OAuth redirect callback
   * 
   * @return void
   */
  private function handleAuthRedirect(): void
  {
    try {
      $state = $this->sanitizeInput('state', true);
      $code = $this->sanitizeInput('code', true);

      if (!$this->isValidState($state)) {
        throw new InvalidArgumentException('Invalid state parameter format');
      }

      if (!$this->isValidAuthCode($code)) {
        throw new InvalidArgumentException('Invalid authorization code format');
      }

      $db = Utils::get_sqlite_db(self::AUTH_DB_NAME . '.db', self::AUTH_DB_NAME);
      if (!$db) {
        throw new RuntimeException("Unable to access auth database");
      }

      // Use prepared statement for security
      $stmt = $db->prepare("INSERT INTO " . self::AUTH_DB_NAME . " (state, code) VALUES (:state, :code)");
      if (!$stmt) {
        throw new RuntimeException("Failed to prepare insert statement: " . $db->lastErrorMsg());
      }

      $stmt->bindParam(':state', $state, SQLITE3_TEXT);
      $stmt->bindParam(':code', $code, SQLITE3_TEXT);
      $result = $stmt->execute();

      if ($result) {
        $content = '<p class="center-text">Authentication successful! You can now close this window and return to the game.</p>
                    <button class="button-6" onclick="window.close();">Close Window</button>';
      } else {
        throw new RuntimeException("Failed to store authentication data: " . $db->lastErrorMsg());
      }

      $this->renderTemplate($content);
      $db->close();
    } catch (Exception $e) {
      error_log("OAuth redirect error: " . $e->getMessage());
      $content = '<p class="center-text error">Authentication failed. Please try again.</p>
                <button class="button-6" onclick="window.close();">Close Window</button>';
      $this->renderTemplate($content);
    }
  }

  /**
   * Renders HTML template with content
   * 
   * @param string $content The content to insert into template
   * @return void
   */
  private function renderTemplate(string $content): void
  {
    $templatePath = 'templates/oauth-redirect.htm';

    if (!file_exists($templatePath)) {
      echo $content; // Fallback to plain content
      return;
    }

    $htmlTemplate = file_get_contents($templatePath);
    if ($htmlTemplate === false) {
      echo $content; // Fallback to plain content
      return;
    }

    $htmlContent = str_replace('#CONTENT#', $content, $htmlTemplate);
    echo $htmlContent;
  }

  /**
   * Main method to handle OAuth operations
   * 
   * @return void
   */
  public function handleRequest(): void
  {
    try {
      // Handle GET requests (OAuth callbacks)
      if (isset($_GET['code'], $_GET['state'])) {
        $this->handleAuthRedirect();
        return;
      }

      // Handle POST requests
      if (!isset($_POST['type'])) {
        http_response_code(400);
        echo 'Missing operation type';
        return;
      }

      $operationType = (int)$this->sanitizeInput('type', true);

      switch ($operationType) {
        case self::OP_HTTP_REQUEST:
          $url = $this->sanitizeInput('url', true);
          $this->makeHttpRequest($url);
          break;

        case self::OP_FACEBOOK_AUTH:
          $config = self::PROVIDER_CONFIGS[self::OP_FACEBOOK_AUTH];
          $this->checkAuthPassport($config['db'], $config['table']);
          break;

        case self::OP_GOOGLE_AUTH:
          $config = self::PROVIDER_CONFIGS[self::OP_GOOGLE_AUTH];
          $this->checkAuthPassport($config['db'], $config['table']);
          break;

        case self::OP_CUSTOM_AUTH:
          $dbName = $this->sanitizeInput('dbname', true);
          // Validate database name to prevent directory traversal
          if (!preg_match('/^[a-zA-Z0-9_-]+$/', $dbName)) {
            throw new InvalidArgumentException('Invalid database name format');
          }
          $this->checkAuthPassport($dbName);
          break;

        case self::OP_POPUP_SCRIPT:
          // This operation seems to be incomplete in original code
          http_response_code(501);
          echo 'Popup script operation not implemented';
          break;

        default:
          http_response_code(400);
          echo 'Invalid operation type';
          break;
      }
    } catch (InvalidArgumentException $e) {
      http_response_code(400);
      echo 'Invalid request: ' . $e->getMessage();
    } catch (Exception $e) {
      error_log("OAuth handler error: " . $e->getMessage());
      http_response_code(500);
      echo 'Internal server error';
    }
  }
}

// Execute OAuth handling
try {
  $oauthHandler = new OAuthHandler();
  $oauthHandler->handleRequest();
} catch (Exception $e) {
  error_log("Fatal OAuth error: " . $e->getMessage());
  http_response_code(500);
  echo 'Service unavailable';
}

exit();
