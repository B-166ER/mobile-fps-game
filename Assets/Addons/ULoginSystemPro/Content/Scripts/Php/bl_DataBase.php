<?php

declare(strict_types=1);

include_once("bl_Common.php");
include_once("bl_Functions.php");

/**
 * Class DatabaseOperations
 * Handles database operations for user data management
 */
class DatabaseOperations
{
    private mysqli $connection;
    private Functions $functions;
    private array $postData;

    public function __construct()
    {
        Utils::check_session($_POST['sid'] ?? '');
        $this->connection = Connection::dbConnect();
        $this->functions = new Functions($this->connection);
        $this->postData = $this->sanitizeInputs();
        $this->validateRequest();
    }

    /**
     * Sanitize all POST inputs
     */
    private function sanitizeInputs(): array
    {
        $data = [];

        if (isset($_POST['sid'])) {
            $data['sid'] = Utils::sanitaze_var($_POST['sid'], $this->connection);
        }
        if (isset($_POST['name'])) {
            $data['name'] = Utils::sanitaze_var($_POST['name'], $this->connection, $data['sid'] ?? '');
        }
        if (isset($_POST['id'])) {
            $data['id'] = Utils::sanitaze_var($_POST['id'], $this->connection, $data['sid'] ?? '');
        }
        if (isset($_POST['typ'])) {
            $data['type'] = Utils::sanitaze_var($_POST['typ'], $this->connection, $data['sid'] ?? '');
        }
        if (isset($_POST['key'])) {
            $data['key'] = Utils::sanitaze_var($_POST['key'], $this->connection, $data['sid'] ?? '');
        }
        if (isset($_POST['values'])) {
            $data['values'] = Utils::sanitaze_var($_POST['values'], $this->connection, $data['sid'] ?? '');
        }
        if (isset($_POST['hash'])) {
            $data['hash'] = Utils::sanitaze_var($_POST['hash'], $this->connection, $data['sid'] ?? '');
        }
        if (isset($_POST['data'])) {
            // check if data value start with ecr-
            if (substr($_POST['data'], 0, 4) === 'ecr-') {
                // remove ecr- from data
                $data['data'] = substr($_POST['data'], 4);
                $data['data'] = Utils::sanitaze_var($data['data'], $this->connection, $data['sid'] ?? '');
            } else {
                $data['data'] = safe($_POST['data']);
                $data['data'] = stripslashes($data['data']);
            }
        }

        return $data;
    }

    /**
     * Validate request hash
     */
    private function validateRequest(): void
    {
        if (empty($this->postData['name']) || empty($this->postData['hash'])) {
            http_response_code(400);
            exit();
        }

        $real_hash = Utils::get_secret_hash($this->postData['name']);
        if ($real_hash !== $this->postData['hash']) {
            http_response_code(401);
            exit();
        }
    }

    /**
     * Process the database operation based on type
     */
    public function processOperation(): void
    {
        $type = (int)($this->postData['type'] ?? 0);

        switch ($type) {
            case 1:
                $this->updateUserRows();
                break;
            case 2:
                $this->updateUserIP();
                break;
            case 3:
                $this->updatePlayTime();
                break;
            case 4:
                $this->checkIfUserExist();
                break;
            case 6:
                $this->updateUserCoins();
                break;
            case 7:
                $this->insertCoinPurchase();
                break;
            case 8:
                $this->updateUserRow();
                break;
            case 9:
                $this->sumUserRows();
                break;
            default:
                http_response_code(400);
                exit();
        }
    }

    public function __destruct()
    {
        // Return connection to pool instead of closing it
        Connection::returnConnection($this->connection);
    }


    /**
     * Update user data from given assoc array
     */
    private function updateUserRows(): void
    {
        if ($this->functions->update_user_data_safe(
            $this->postData['key'] ?? '',
            $this->postData['values'] ?? '',
            'id',
            $this->postData['id'] ?? '',
            true
        )) {
            success_response();
        } else {
            fail_response();
        }
    }

    /**
     * Update user IP address
     */
    private function updateUserIP(): void
    {
        $ip = Utils::sanitaze_var($_POST['nIP'] ?? '', $this->connection, $this->postData['sid'] ?? '');

        if ($this->functions->update_user_row_safe('ip', $ip, 'name', $this->postData['name'] ?? '')) {
            echo "successip";
        }
    }

    /**
     * Update player play time
     */
    private function updatePlayTime(): void
    {
        $sql = "UPDATE " . PLAYERS_DB . " SET playtime=playtime+? WHERE id=?";

        if ($stmt = $this->connection->prepare($sql)) {
            $values = (int)($this->postData['values'] ?? 0);
            $id = (int)($this->postData['id'] ?? 0);

            $stmt->bind_param('ii', $values, $id);

            if ($stmt->execute()) {
                success_response();
            } else {
                die(mysqli_error($this->connection));
            }
            $stmt->close();
        } else {
            die(mysqli_error($this->connection));
        }
    }

    /**
     * Check if user exists
     */
    private function checkIfUserExist(): void
    {
        if ($this->functions->user_exist_custom(
            $this->postData['key'] ?? '',
            $this->postData['values'] ?? ''
        )) {
            success_response();
        } else {
            http_response_code(409);
        }
    }

    /**
     * Update user coins
     */
    private function updateUserCoins(): void
    {
        $param = Utils::sanitaze_var($_POST['param'] ?? '', $this->connection, $this->postData['sid'] ?? '');

        $coins = (int)($this->postData['values'] ?? 0);
        $key = (int)($this->postData['key'] ?? 0);
        $id = $this->postData['id'] ?? '';

        $current_coins_row = $this->functions->get_user_row($id, 'coins');
        $split_coins = explode('&', $current_coins_row);
        $current_coin = (int)($split_coins[(int)$param] ?? 0);

        if ($key === 1) {
            $current_coin = $current_coin + $coins;
        } else {
            $current_coin = $current_coin - $coins;
        }

        $split_coins[(int)$param] = $current_coin;
        $current_coins_row = implode('&', $split_coins);

        $sql = "UPDATE " . PLAYERS_DB . " SET coins=? WHERE id=?";

        if ($stmt = $this->connection->prepare($sql)) {
            $stmt->bind_param('ss', $current_coins_row, $id);

            if ($stmt->execute()) {
                Response($current_coin, $this->postData['sid'] ?? '');
            } else {
                fail_response();
            }
            $stmt->close();
        } else {
            fail_response();
        }
    }

    /**
     * Insert coin purchase
     */
    private function insertCoinPurchase(): void
    {
        $purchase_info = json_decode($this->postData['data'] ?? '{}', true);

        if (!$purchase_info) {
            fail_response();
            return;
        }

        $id = $this->postData['id'] ?? '';
        $coins_data = $this->functions->insert_coins(
            $purchase_info["coins"] ?? 0,
            $purchase_info["coinID"] ?? 0,
            $id,
            1
        );

        $pid = $purchase_info["productID"] ?? '';
        $receipt = $purchase_info["receipt"] ?? '';

        // Update coins
        $sql1 = "UPDATE " . PLAYERS_DB . " SET coins=? WHERE id=?";
        $sql2 = "INSERT INTO " . PURCHASES_DB . " (product_id, receipt, user_id) VALUES (?, ?, ?)";

        $this->connection->autocommit(false);

        try {
            // Update coins
            if ($stmt1 = $this->connection->prepare($sql1)) {
                $stmt1->bind_param('ss', $coins_data, $id);
                $stmt1->execute();
                $stmt1->close();
            } else {
                throw new Exception('Failed to prepare coins update statement');
            }

            // Insert purchase record
            if ($stmt2 = $this->connection->prepare($sql2)) {
                $stmt2->bind_param('sss', $pid, $receipt, $id);
                $stmt2->execute();
                $stmt2->close();
            } else {
                throw new Exception('Failed to prepare purchase insert statement');
            }

            $this->connection->commit();

            $split_coins = explode('&', $coins_data);
            $newCoins = $split_coins[(int)($purchase_info["coinID"] ?? 0)] ?? 0;
            Response($newCoins, $this->postData['sid'] ?? '');
        } catch (Exception $e) {
            $this->connection->rollback();
            fail_response();
        } finally {
            $this->connection->autocommit(true);
        }
    }

    /**
     * Update a single user row
     */
    private function updateUserRow(): void
    {
        if ($this->functions->update_user_row_safe(
            $this->postData['key'] ?? '',
            $this->postData['data'] ?? '',
            'id',
            $this->postData['id'] ?? ''
        )) {
            success_response();
        } else {
            fail_response();
        }
    }

    /**
     * Sum integer values from given keys
     */
    private function sumUserRows(): void
    {
        if ($this->functions->update_user_data_safe(
            $this->postData['key'] ?? '',
            $this->postData['values'] ?? '',
            'id',
            $this->postData['id'] ?? '',
            false
        )) {
            success_response();
        } else {
            fail_response();
        }
    }
}

// Initialize and process the operation
$dbOps = new DatabaseOperations();
$dbOps->processOperation();
