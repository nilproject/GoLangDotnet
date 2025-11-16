package main

import "fmt"
//import "time"

/*func hello() string {
	c := make(chan int);

	go func(){ time.Sleep(1 * time.Second); c <- 10; }()

	fmt.Print("begin await\n");

	t := <-c;

	fmt.Print("received ", t, "\n");
	
	return "hello, world"
}*/

func async(c <-chan int) {
	for i:= 0; ; i++ {
		var v = <-c;
		fmt.Print(i, v, "\n");
	}
}

/*func foo() func() string {
	return func() string { return "hello" }
}*/

//func hello() (s string) {
//	s = "hello"
//	return s
//}
//
//func main() {
//	fmt.Print(hello(), "\n")
//}