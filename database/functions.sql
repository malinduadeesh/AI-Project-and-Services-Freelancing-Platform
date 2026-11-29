-- Member 4: average rating received by a freelancer.
-- MariaDB 10.11 syntax. Review.Receiver_ID is the User_ID of the reviewed
-- person; Review.Rating is an integer from 1 through 5.

DELIMITER //

DROP FUNCTION IF EXISTS fn_average_freelancer_rating//
CREATE FUNCTION fn_average_freelancer_rating(p_freelancer_id INT)
RETURNS DECIMAL(3,2)
NOT DETERMINISTIC
READS SQL DATA
BEGIN
    DECLARE v_average_rating DECIMAL(5,2) DEFAULT NULL;

    SELECT ROUND(AVG(Rating), 2)
      INTO v_average_rating
      FROM Review
     WHERE Receiver_ID = p_freelancer_id;

    -- Return NULL when the freelancer has not received any rated reviews.
    RETURN v_average_rating;
END//

DELIMITER ;
