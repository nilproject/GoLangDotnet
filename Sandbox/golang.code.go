package main

import "fmt"
//import "time"
import "debug"

/*func hello() string {
	c := make(chan int);

	go func(){ time.Sleep(1 * time.Second); c <- 10; }()

	fmt.Print("begin await\n");

	t := <-c;

	fmt.Print("received ", t, "\n");
	
	return "hello, world"
}*/

func async(c <-chan int) int {
	for i:= 0; i < 3; i++ {
		var v = <-c;
		fmt.Print(i, v, "\n");
	}

	return 777
}

func main() {
	ch := make(chan int, 100)
	go async(ch)
	for i := range 10 {
		fmt.Print("iteration", i)
		ch <- i;
	}
}

func closingChannel() {
	ch := make(chan int, 100)
	close(ch)
}

/*func main() {
	i := 0
	for i < 10 {
		fmt.Print(i)
		i++
	}
}*/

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