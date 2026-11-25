using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;


public class CarController : MonoBehaviour
{
    [SerializeField] WheelJoint2D backWheel;
    [SerializeField] WheelJoint2D frontWheel;
    JointMotor2D motor;


        bool moveForward = false;
        bool moveBackward = false;
        float speed = 0f;
        bool isGrounded = true;
        Rigidbody2D rb2d;


    void Start()
    {
        rb2d = GetComponent<Rigidbody2D>();
        motor.maxMotorTorque = 10000;
    }

    void Update() {
        if(Input.GetKey(KeyCode.RightArrow)){
            moveBackward = false;
            moveForward = true;
        }
        else if(Input.GetKey(KeyCode.LeftArrow)){
            moveBackward = true;
            moveForward = false;
        }
        else{
            moveBackward = false;
            moveForward = false;
        }

        if(frontWheel.GetComponent<Collider2D>().IsTouchingLayers() 
            || backWheel.GetComponent<Collider2D>().IsTouchingLayers()){
            isGrounded = true;
        }
        else{
            isGrounded = false;
        }
    }

    void FixedUpdate()
    {
        CheckGameOver();
        MoveOnGroud();

        if(!isGrounded){
            MoveInAir();
        }
    }

    void MoveOnGroud(){
        if(moveForward){
            if(frontWheel.attachedRigidbody.angularVelocity > -2000){
                speed += 40;
                motor.motorSpeed = speed;
            }

            motor.motorSpeed = 1000;
            frontWheel.motor = motor;
            backWheel.motor = motor;
            backWheel.useMotor = true;
            frontWheel.useMotor = true;
        }
        else if(moveBackward){
            if(frontWheel.attachedRigidbody.angularVelocity < 2000){
                speed -= 40;
                motor.motorSpeed = speed;
            }

            motor.motorSpeed = -1000;
            frontWheel.motor = motor;
            backWheel.motor = motor;
            backWheel.useMotor = true;
            frontWheel.useMotor = true;
        }
        else{
            speed = -frontWheel.attachedRigidbody.angularVelocity;
            backWheel.useMotor = false;
            frontWheel.useMotor = false;
        }
    }

    void MoveInAir(){
        backWheel.useMotor = false;
        frontWheel.useMotor = false;

        if(moveForward){
            if(rb2d.angularVelocity < 200){
                rb2d.AddTorque(10f);
            }
        }
        else if(moveBackward){
            if(rb2d.angularVelocity > -200){
                rb2d.AddTorque(-10f);
            }    
        }
    }

    void CheckGameOver(){
        Vector2 rayDir = transform.up;
        RaycastHit2D[] hit = Physics2D.RaycastAll(transform.position, rayDir, 0.7f);
        Debug.DrawRay(transform.position, rayDir * 0.7f, Color.red);

        if(hit.Length > 1){
            GameOver();
        } 
    }

   void GameOver(){
       SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
   }
    void OnTriggerEnter2D(Collider2D collider) {
        if(collider.gameObject.CompareTag("deadZone")){
            GameOver();
        }    
    }
}
