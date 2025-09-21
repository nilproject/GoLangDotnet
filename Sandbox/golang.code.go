package main

import "fmt"
import "time"

func main() {
	go ((fmt.Print))("hello", "world")

	time.Sleep(500 * time.Millisecond)
}


