package main

import "fmt"
import "time"


func output(c <-chan int) {
	for i:= 0; ; i++ {
		var v = <-c;
		fmt.Print(i, v, "\n");
	}
}

/*func main() {
	c := make(chan int, 100)
	go output(c)
	for index := range 10000 {
		c <- index
		time.Sleep(1 * time.Second)
	}
}*/