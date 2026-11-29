-- Member 4: maintain the paid total and payment status for each assignment.
-- MariaDB 10.11 syntax. Run after the shared schema and Member 4 payment
-- columns have been created; see docs/member4/sql-objects.md.
--
-- Payment.Payment_Status = 'Paid' means that payment transaction settled.
-- Project_Assignment.Payment_Status summarizes all settled payments against
-- the assignment price: Unpaid, Partially Paid, or Paid.

DELIMITER //

DROP TRIGGER IF EXISTS trg_payment_after_insert//
CREATE TRIGGER trg_payment_after_insert
AFTER INSERT ON Payment
FOR EACH ROW
BEGIN
    IF NEW.Payment_Status = 'Paid' THEN
        UPDATE Project_Assignment
        SET Payment_Status = CASE
                WHEN Amount_Paid + NEW.Amount >= Price THEN 'Paid'
                WHEN Amount_Paid + NEW.Amount > 0 THEN 'Partially Paid'
                ELSE 'Unpaid'
            END,
            Amount_Paid = Amount_Paid + NEW.Amount
        WHERE Project_ID = NEW.Project_ID
          AND Freelancer_ID = NEW.Freelancer_ID
          AND Amount_Paid + NEW.Amount <= Price;

        IF ROW_COUNT() = 0 THEN
            SIGNAL SQLSTATE '45000'
                SET MESSAGE_TEXT = 'Payment exceeds the remaining assignment price or the assignment was not found';
        END IF;
    END IF;
END//

DROP TRIGGER IF EXISTS trg_payment_after_update//
CREATE TRIGGER trg_payment_after_update
AFTER UPDATE ON Payment
FOR EACH ROW
BEGIN
    DECLARE v_delta DECIMAL(12,2) DEFAULT 0.00;

    IF NEW.Project_ID = OLD.Project_ID
       AND NEW.Freelancer_ID = OLD.Freelancer_ID THEN
        SET v_delta = IF(NEW.Payment_Status = 'Paid', NEW.Amount, 0.00)
                    - IF(OLD.Payment_Status = 'Paid', OLD.Amount, 0.00);

        IF v_delta > 0 THEN
            UPDATE Project_Assignment
            SET Payment_Status = CASE
                    WHEN Amount_Paid + v_delta >= Price THEN 'Paid'
                    WHEN Amount_Paid + v_delta > 0 THEN 'Partially Paid'
                    ELSE 'Unpaid'
                END,
                Amount_Paid = Amount_Paid + v_delta
            WHERE Project_ID = NEW.Project_ID
              AND Freelancer_ID = NEW.Freelancer_ID
              AND Amount_Paid + v_delta <= Price;

            IF ROW_COUNT() = 0 THEN
                SIGNAL SQLSTATE '45000'
                    SET MESSAGE_TEXT = 'Updated payment exceeds the remaining assignment price';
            END IF;
        ELSEIF v_delta < 0 THEN
            UPDATE Project_Assignment
            SET Payment_Status = CASE
                    WHEN Amount_Paid + v_delta >= Price THEN 'Paid'
                    WHEN Amount_Paid + v_delta > 0 THEN 'Partially Paid'
                    ELSE 'Unpaid'
                END,
                Amount_Paid = Amount_Paid + v_delta
            WHERE Project_ID = NEW.Project_ID
              AND Freelancer_ID = NEW.Freelancer_ID
              AND Amount_Paid + v_delta >= 0;

            IF ROW_COUNT() = 0 THEN
                SIGNAL SQLSTATE '45000'
                    SET MESSAGE_TEXT = 'Assignment paid total is inconsistent with the payment being updated';
            END IF;
        END IF;
    ELSE
        -- The payment was moved to another assignment: remove its settled
        -- amount from the old assignment before adding it to the new one.
        IF OLD.Payment_Status = 'Paid' THEN
            UPDATE Project_Assignment
            SET Payment_Status = CASE
                    WHEN Amount_Paid - OLD.Amount >= Price THEN 'Paid'
                    WHEN Amount_Paid - OLD.Amount > 0 THEN 'Partially Paid'
                    ELSE 'Unpaid'
                END,
                Amount_Paid = Amount_Paid - OLD.Amount
            WHERE Project_ID = OLD.Project_ID
              AND Freelancer_ID = OLD.Freelancer_ID
              AND Amount_Paid >= OLD.Amount;

            IF ROW_COUNT() = 0 THEN
                SIGNAL SQLSTATE '45000'
                    SET MESSAGE_TEXT = 'Old assignment paid total is inconsistent with the payment being moved';
            END IF;
        END IF;

        IF NEW.Payment_Status = 'Paid' THEN
            UPDATE Project_Assignment
            SET Payment_Status = CASE
                    WHEN Amount_Paid + NEW.Amount >= Price THEN 'Paid'
                    WHEN Amount_Paid + NEW.Amount > 0 THEN 'Partially Paid'
                    ELSE 'Unpaid'
                END,
                Amount_Paid = Amount_Paid + NEW.Amount
            WHERE Project_ID = NEW.Project_ID
              AND Freelancer_ID = NEW.Freelancer_ID
              AND Amount_Paid + NEW.Amount <= Price;

            IF ROW_COUNT() = 0 THEN
                SIGNAL SQLSTATE '45000'
                    SET MESSAGE_TEXT = 'Updated payment exceeds the new assignment price or the assignment was not found';
            END IF;
        END IF;
    END IF;
END//

DROP TRIGGER IF EXISTS trg_payment_after_delete//
CREATE TRIGGER trg_payment_after_delete
AFTER DELETE ON Payment
FOR EACH ROW
BEGIN
    IF OLD.Payment_Status = 'Paid' THEN
        UPDATE Project_Assignment
        SET Payment_Status = CASE
                WHEN Amount_Paid - OLD.Amount >= Price THEN 'Paid'
                WHEN Amount_Paid - OLD.Amount > 0 THEN 'Partially Paid'
                ELSE 'Unpaid'
            END,
            Amount_Paid = Amount_Paid - OLD.Amount
        WHERE Project_ID = OLD.Project_ID
          AND Freelancer_ID = OLD.Freelancer_ID
          AND Amount_Paid >= OLD.Amount;

        IF ROW_COUNT() = 0 THEN
            SIGNAL SQLSTATE '45000'
                SET MESSAGE_TEXT = 'Assignment paid total is inconsistent with the payment being deleted';
        END IF;
    END IF;
END//

DELIMITER ;
